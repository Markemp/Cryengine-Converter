using CgfConverter.Renderers.USD.Attributes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgfConverterTests.UnitTests;

[TestClass]
[TestCategory("unit")]
public class UsdAttributeTests
{
    [TestMethod]
    public void Serialize_String_IsQuoted() =>
        Assert.AreEqual("uniform string cryengine:submaterialName = \"glass\"",
            new UsdAttribute<string>("cryengine:submaterialName", "glass", true).Serialize(0));

    [TestMethod]
    public void Serialize_String_EscapesBackslashesAndQuotes() =>
        Assert.AreEqual("string note = \"a\\\\b \\\"c\\\"\"",
            new UsdAttribute<string>("note", "a\\b \"c\"").Serialize(0));

    [TestMethod]
    public void Serialize_Int_IsUnquoted() =>
        Assert.AreEqual("uniform int cryengine:submaterialIndex = 11",
            new UsdAttribute<int>("cryengine:submaterialIndex", 11, true).Serialize(0));
}
