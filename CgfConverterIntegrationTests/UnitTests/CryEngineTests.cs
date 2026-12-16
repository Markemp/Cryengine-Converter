using CgfConverter;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.IO;
using CgfConverter.PackFileSystem;

namespace CgfConverterTests.UnitTests;

[TestClass]
[TestCategory("unit")]
public class CryEngineTests
{
    [TestMethod]
    public void ProcessCryengineFiles_FileNotFoundException()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var ce = new CryEngine("filename.chr", new RealFileSystem(dir.FullName));
            Assert.ThrowsExactly<FileNotFoundException>(ce.ProcessCryengineFiles);
        }
        finally
        {
            dir.Delete(true);
        }
    }
}
