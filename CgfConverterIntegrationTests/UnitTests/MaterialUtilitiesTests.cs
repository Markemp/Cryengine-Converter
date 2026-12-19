using System.Linq;
using CgfConverter.Models.Materials;
using CgfConverter.Utils;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgfConverterTests.UnitTests;

/// <summary>
/// KCD2 .mtl files reference most textures relative to the .mtl itself ("./m_head_henry_diff.tif").
/// They are rewritten at load so every renderer resolves them like game-root paths.
/// </summary>
[TestClass]
[TestCategory("unit")]
public class MaterialUtilitiesTests
{
    private const string MtlPath = "D:/depot/kcd2/Objects/characters/head/m_head_henry_m01.mtl";
    private const string MtlDir = "D:/depot/kcd2/Objects/characters/head";

    private static Material WithTexture(string file) => new() { Textures = [new Texture { File = file }] };

    // Separators don't matter: ResolveTextureFile normalizes them.
    private static void AssertPath(string expected, string? actual) => Assert.AreEqual(expected, actual?.Replace('\\', '/'));

    // MWO's forestcolony_colbuilda.mtl has an empty <MaterialRef /> among its submaterials; one that
    // names a missing file is no better. Either must keep its slot, not lose the whole .mtl.
    [TestMethod]
    public void FromStream_EmptyOrMissingMaterialRef_KeepsItsSlotAndTheOtherSubmaterials()
    {
        const string mtl = """
            <Material MtlFlags="524544">
             <SubMaterials>
              <Material Name="metal" Shader="Illum" Diffuse="1,1,1"/>
              <MaterialRef />
              <MaterialRef Name="objects/gone/missing" />
              <Material Name="window" Shader="Illum" Diffuse="1,1,1"/>
             </SubMaterials>
            </Material>
            """;
        using var stream = new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(mtl));

        var material = MaterialUtilities.FromStream(stream, "colbuild", System.IO.Path.GetTempPath());

        var names = material.SubMaterials!.Select(m => m.Name).ToArray();
        CollectionAssert.AreEqual(new[] { "metal", "material1", "material2", "window" }, names);
    }

    [TestMethod]
    [DataRow("./m_head_henry_diff.tif", "m_head_henry_diff.tif")]
    [DataRow(".\\m_head_henry_diff.tif", "m_head_henry_diff.tif")]
    [DataRow("./sub/x.tif", "sub/x.tif")]
    public void ResolveRelativeTextures_DotSlash_IsRelativeToMtlFolder(string file, string expectedRelative)
    {
        var material = WithTexture(file);

        MaterialUtilities.ResolveRelativeTextures(material, MtlPath);

        AssertPath($"{MtlDir}/{expectedRelative}", material.Textures![0].File);
    }

    [TestMethod]
    public void ResolveRelativeTextures_DotDotSlash_IsRelativeToParentFolder()
    {
        var material = WithTexture("../../shared/skin_dt.tif");

        MaterialUtilities.ResolveRelativeTextures(material, MtlPath);

        AssertPath("D:/depot/kcd2/Objects/shared/skin_dt.tif", material.Textures![0].File);
    }

    [TestMethod]
    [DataRow("objects/characters/humans/male/head/base/base_head/skin_dt.tif")]
    [DataRow("D:/textures/x.dds")]
    [DataRow("textures/defaults/white.dds")]
    [DataRow(".hidden/x.tif")]
    public void ResolveRelativeTextures_OtherPaths_AreUnchanged(string file)
    {
        var material = WithTexture(file);

        MaterialUtilities.ResolveRelativeTextures(material, MtlPath);

        Assert.AreEqual(file, material.Textures![0].File);
    }

    [TestMethod]
    public void ResolveRelativeTextures_RelativeMtlPath_StaysRelative()
    {
        // Pak file systems use paths relative to the game root, so the result must not be made absolute.
        var material = WithTexture("./x.tif");

        MaterialUtilities.ResolveRelativeTextures(material, "objects/head/head.mtl");

        AssertPath("objects/head/x.tif", material.Textures![0].File);
    }

    [TestMethod]
    public void ResolveRelativeTextures_SubMaterials_AreRewritten()
    {
        var sub = WithTexture("./sub.tif");
        var material = new Material { SubMaterials = [sub, new Material()] };

        MaterialUtilities.ResolveRelativeTextures(material, MtlPath);

        AssertPath($"{MtlDir}/sub.tif", sub.Textures![0].File);
    }

    [TestMethod]
    public void ResolveRelativeTextures_MaterialThatIsItsOwnSubMaterial_Terminates()
    {
        // FromStream makes a basic material its own single submaterial.
        var material = WithTexture("./x.tif");
        material.SubMaterials = [material];

        MaterialUtilities.ResolveRelativeTextures(material, MtlPath);

        AssertPath($"{MtlDir}/x.tif", material.Textures![0].File);
    }

    [TestMethod]
    public void ResolveRelativeTextures_TextureWithoutFile_IsSkipped()
    {
        var material = new Material { Textures = [new Texture { File = null }] };

        MaterialUtilities.ResolveRelativeTextures(material, MtlPath);

        Assert.IsNull(material.Textures![0].File);
    }
}
