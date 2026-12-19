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

    [TestMethod]
    public void ChosenLooseClip_IsLoadedAsACafInsteadOfTheChrparamsList()
    {
        // A .chrparams can also take every .caf in its folders (KCD2: "*/*.caf", 2,041 clips for the male)
        var files = new RecordingFileSystem();
        var ce = new CryEngine("chars/model.chr", files,
            new CryEngineOptions(IncludeAnimations: true, AnimationDatabases: ["anims/cinematics/intro/intro_henry.caf"]));

        ce.CreateAnimations();

        CollectionAssert.Contains(files.Requested, "anims/cinematics/intro/intro_henry.caf");
        Assert.IsFalse(files.Requested.Any(p => p.EndsWith(".dba") || p.EndsWith(".chrparams")),
            string.Join(", ", files.Requested));
    }

    [TestMethod]
    public void ChosenLooseClips_CanBeAFolderWildcard_AndMixWithDatabases()
    {
        var gameDir = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        var folder = Path.Combine(gameDir, "anims", "cinematics", "intro");
        Directory.CreateDirectory(folder);
        foreach (var name in new[] { "intro_henry.caf", "intro_konrad.caf" })
            File.WriteAllBytes(Path.Combine(folder, name), []);
        File.WriteAllBytes(Path.Combine(gameDir, "anims", "elsewhere.caf"), []);
        try
        {
            var files = new RecordingFileSystem();
            var ce = new CryEngine("chars/model.chr", files, new CryEngineOptions(ObjectDir: gameDir, IncludeAnimations: true,
                AnimationDatabases: ["anims/cinematics/intro/*.caf", "anims/chosen.dba"]));

            ce.CreateAnimations();

            var loaded = files.Requested.Select(Path.GetFileName).OrderBy(n => n).ToList();
            CollectionAssert.AreEqual(new[] { "chosen.dba", "intro_henry.caf", "intro_konrad.caf" }, loaded,
                string.Join(", ", files.Requested));
        }
        finally
        {
            Directory.Delete(gameDir, true);
        }
    }

    [TestMethod]
    public void ChosenDatabase_CanBeAWildcard()
    {
        var gameDir = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        Directory.CreateDirectory(Path.Combine(gameDir, "anims"));
        foreach (var name in new[] { "male_baker.dba", "male_combat.dba", "female_baker.dba" })
            File.WriteAllBytes(Path.Combine(gameDir, "anims", name), []);
        try
        {
            var files = new RecordingFileSystem();
            var ce = new CryEngine("chars/model.chr", files, new CryEngineOptions(
                ObjectDir: gameDir, IncludeAnimations: true, AnimationDatabases: ["anims/male_*.dba"]));

            ce.CreateAnimations();

            var loaded = files.Requested.Select(Path.GetFileName).OrderBy(n => n).ToList();
            CollectionAssert.AreEqual(new[] { "male_baker.dba", "male_combat.dba" }, loaded,
                string.Join(", ", files.Requested));
        }
        finally
        {
            Directory.Delete(gameDir, true);
        }
    }
}
