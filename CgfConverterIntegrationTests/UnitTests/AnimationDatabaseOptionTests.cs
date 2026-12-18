using CgfConverter;
using CgfConverter.PackFileSystem;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CgfConverterTests.UnitTests;

/// <summary>
/// -animdb limits -anim to the named databases: a character's .chrparams can pull in
/// hundreds (KCD2's male lists 269), more than fit in memory at once.
/// </summary>
[TestClass]
[TestCategory("unit")]
public class AnimationDatabaseOptionTests
{
    private sealed class RecordingFileSystem : IPackFileSystem
    {
        public List<string> Requested { get; } = [];
        public Stream GetStream(string path)
        {
            Requested.Add(path.Replace('\\', '/'));
            if (path.EndsWith(".chrparams"))
                return new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
                    "<Params><AnimationList><Animation name=\"$TracksDatabase\" path=\"anims/listed.dba\"/>" +
                    "<Animation name=\"walk\" path=\"anims/walk.caf\"/></AnimationList></Params>"));
            throw new FileNotFoundException(path);
        }
        public bool Exists(string path) => false;
        public string[] Glob(string pattern) => [];
        public byte[] ReadAllBytes(string path) => throw new FileNotFoundException(path);
    }

    [TestMethod]
    public void ChosenDatabases_AreLoadedInsteadOfTheChrparamsList()
    {
        var files = new RecordingFileSystem();
        var ce = new CryEngine("chars/model.chr", files,
            new CryEngineOptions(IncludeAnimations: true, AnimationDatabases: ["anims/chosen.dba"]));

        ce.CreateAnimations();

        CollectionAssert.Contains(files.Requested, "anims/chosen.dba");
        Assert.IsFalse(files.Requested.Any(p => p.EndsWith(".chrparams") || p.Contains("listed") || p.Contains("walk")),
            string.Join(", ", files.Requested));
    }

    [TestMethod]
    public void WithoutChosenDatabases_TheChrparamsListIsUsed()
    {
        var files = new RecordingFileSystem();
        var ce = new CryEngine("chars/model.chr", files, new CryEngineOptions(IncludeAnimations: true));

        ce.CreateAnimations();

        CollectionAssert.Contains(files.Requested, "anims/listed.dba");
    }
}
