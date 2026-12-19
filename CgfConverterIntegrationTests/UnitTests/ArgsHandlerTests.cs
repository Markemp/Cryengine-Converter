using System;
using System.IO;
using CgfConverter;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgfConverterTests.UnitTests;

[TestClass]
[TestCategory("unit")]
public class ArgsHandlerTests
{
    private string _tempDir = string.Empty;

    [TestInitialize]
    public void Setup()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "ArgsHandlerTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, true);
    }

    private string CreateFile(string name, string contents = "")
    {
        var path = Path.Combine(_tempDir, name);
        File.WriteAllText(path, contents);
        return path;
    }

    [TestMethod]
    [DataRow("-version")]
    [DataRow("--version")]
    [DataRow("-VERSION")]
    public void ProcessArgs_Version_ReturnsZeroAndSetsVersionRequested(string flag)
    {
        var handler = new ArgsHandler();

        var result = handler.ProcessArgs([flag]);

        Assert.AreEqual(0, result);
        Assert.IsTrue(handler.Args.VersionRequested);
        Assert.IsEmpty(handler.Args.InputFiles);
    }

    [TestMethod]
    public void ProcessArgs_Version_PrintsSingleVersionLine()
    {
        var originalOut = Console.Out;
        using var writer = new StringWriter();
        Console.SetOut(writer);
        try
        {
            new ArgsHandler().ProcessArgs(["-version"]);
        }
        finally
        {
            Console.SetOut(originalOut);
        }

        var lines = writer.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.HasCount(1, lines);
        StringAssert.StartsWith(lines[0], "CryEngine Converter v");
    }

    [TestMethod]
    public void ProcessArgs_NoVersionFlag_VersionRequestedIsFalse()
    {
        var input = CreateFile("a.cgf");
        var handler = new ArgsHandler();

        handler.ProcessArgs([input]);

        Assert.IsFalse(handler.Args.VersionRequested);
    }

    [TestMethod]
    public void ProcessArgs_ListFile_AddsEachPathAsInput()
    {
        var a = CreateFile("a.cgf");
        var b = CreateFile("b.cga");
        var list = CreateFile("inputs.txt", $"{a}\n{b}\n");
        var handler = new ArgsHandler();

        var result = handler.ProcessArgs(["@" + list]);

        Assert.AreEqual(0, result);
        CollectionAssert.AreEqual(new[] { a, b }, handler.Args.InputFiles);
    }

    [TestMethod]
    public void ProcessArgs_ListFile_SkipsBlankLinesAndComments()
    {
        var a = CreateFile("a.cgf");
        var b = CreateFile("b.cgf");
        var list = CreateFile("inputs.txt", $"# header comment\n\n{a}\n   \n  # indented comment\n{b}\n");
        var handler = new ArgsHandler();

        var result = handler.ProcessArgs(["@" + list]);

        Assert.AreEqual(0, result);
        CollectionAssert.AreEqual(new[] { a, b }, handler.Args.InputFiles);
    }

    [TestMethod]
    public void ProcessArgs_ListFile_TrimsSurroundingWhitespace()
    {
        var a = CreateFile("a.cgf");
        var list = CreateFile("inputs.txt", $"  \t{a}  \r\n");
        var handler = new ArgsHandler();

        var result = handler.ProcessArgs(["@" + list]);

        Assert.AreEqual(0, result);
        CollectionAssert.AreEqual(new[] { a }, handler.Args.InputFiles);
    }

    [TestMethod]
    public void ProcessArgs_ListFileCombinedWithPositionalInput_AddsBoth()
    {
        var a = CreateFile("a.cgf");
        var b = CreateFile("b.cgf");
        var list = CreateFile("inputs.txt", b);
        var handler = new ArgsHandler();

        var result = handler.ProcessArgs([a, "@" + list]);

        Assert.AreEqual(0, result);
        CollectionAssert.AreEqual(new[] { a, b }, handler.Args.InputFiles);
    }

    [TestMethod]
    public void ProcessArgs_ListFileWithMissingEntry_SkipsMissingEntry()
    {
        var a = CreateFile("a.cgf");
        var missing = Path.Combine(_tempDir, "missing.cgf");
        var list = CreateFile("inputs.txt", $"{missing}\n{a}\n");
        var handler = new ArgsHandler();

        var result = handler.ProcessArgs(["@" + list]);

        Assert.AreEqual(0, result);
        CollectionAssert.AreEqual(new[] { a }, handler.Args.InputFiles);
    }

    [TestMethod]
    public void ProcessArgs_MissingListFile_ReturnsOne()
    {
        var handler = new ArgsHandler();

        var result = handler.ProcessArgs(["@" + Path.Combine(_tempDir, "does_not_exist.txt")]);

        Assert.AreEqual(1, result);
        Assert.IsEmpty(handler.Args.InputFiles);
    }

    [TestMethod]
    [DataRow("-gamedir")]
    [DataRow("-objectdir")]
    [DataRow("-datadir")]
    public void ProcessArgs_GameDirOptions_SetTheDataDir(string option)
    {
        var model = CreateFile("crate.cgf");
        var handler = new ArgsHandler();

        var result = handler.ProcessArgs([model, option, _tempDir]);

        Assert.AreEqual(0, result);
        Assert.AreEqual(_tempDir, handler.Args.DataDir);
    }

    [TestMethod]
    [DataRow("-keepext")]
    [DataRow("-keepextension")]
    public void ProcessArgs_KeepExtension_SetsKeepExtension(string option)
    {
        var model = CreateFile("model.chr");
        var handler = new ArgsHandler();

        var result = handler.ProcessArgs([model, option]);

        Assert.AreEqual(0, result);
        Assert.IsTrue(handler.Args.KeepExtension);
    }

    [TestMethod]
    public void ProcessArgs_AnimDb_CollectsDatabasesAndTurnsOnAnimations()
    {
        var model = CreateFile("model.chr");
        var handler = new ArgsHandler();

        var result = handler.ProcessArgs([model, "-animdb", "a/one.dba", "-animdb", "b/two.dba"]);

        Assert.AreEqual(0, result);
        Assert.IsTrue(handler.Args.IncludeAnimations);
        CollectionAssert.AreEqual(new[] { "a/one.dba", "b/two.dba" }, handler.Args.AnimationDatabases);
    }

    [TestMethod]
    [DataRow("-gamedir")]
    [DataRow("-outputdir")]
    [DataRow("-maxthreads")]
    [DataRow("-loglevel")]
    [DataRow("-excludenode")]
    [DataRow("-excludemat")]
    [DataRow("-excludeshader")]
    [DataRow("-mtl")]
    [DataRow("-infile")]
    [DataRow("-animdb")]
    public void ProcessArgs_OptionMissingItsValue_PrintsUsageAndReturnsOne(string option)
    {
        var input = CreateFile("model.cgf");
        var originalOut = Console.Out;
        using var writer = new StringWriter();
        Console.SetOut(writer);
        int result;
        try
        {
            result = new ArgsHandler().ProcessArgs([input, option]);
        }
        finally
        {
            Console.SetOut(originalOut);
        }

        Assert.AreEqual(1, result);
        StringAssert.Contains(writer.ToString(), "-usage");
    }
}
