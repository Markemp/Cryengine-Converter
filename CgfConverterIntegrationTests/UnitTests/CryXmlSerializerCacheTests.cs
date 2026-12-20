using System;
using System.IO;
using System.Text;
using CgfConverter.CryXmlB;
using CgfConverter.Models.Materials;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgfConverterTests.UnitTests;

/// <summary>
/// XmlSerializer's constructor with extra types generates an assembly each call, and assemblies
/// are never freed: reading every .mtl that way leaked ~24 assemblies a model (1.8 GB per 100 models).
/// </summary>
[TestClass]
[TestCategory("unit")]
public class CryXmlSerializerCacheTests
{
    private const string Mtl = """<Material><SubMaterials><Material Name="metal" Shader="Illum"/></SubMaterials></Material>""";

    private static Stream MtlStream() => new MemoryStream(Encoding.UTF8.GetBytes(Mtl));

    private static void ReadMtlEveryWay()
    {
        CryXmlSerializer.Deserialize<Material>(MtlStream(), true);
        CryXmlSerializer.ExtractMaterials(MtlStream());
        CryXmlSerializer.ExtractMaterials(CryXmlSerializer.ReadStream(MtlStream()));
    }

    [TestMethod]
    public void ReadingMtlsAgain_LoadsNoNewAssemblies()
    {
        ReadMtlEveryWay();
        var before = AppDomain.CurrentDomain.GetAssemblies().Length;

        for (var i = 0; i < 5; i++)
            ReadMtlEveryWay();

        Assert.AreEqual(before, AppDomain.CurrentDomain.GetAssemblies().Length);
    }
}
