using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using CgfConverter.PackFileSystem;
using CgfConverter.Utilities;

namespace CgfConverter;

public sealed class ArgsHandler
{
    public Args Args { get; } = new();

    /// <summary>
    /// Parse command line arguments
    /// </summary>
    /// <param name="inputArgs">list of arguments to parse</param>
    /// <returns>0 on success, 1 if anything went wrong</returns>
    public int ProcessArgs(string[] inputArgs)
    {
        var lookupDataDirs = new List<string>();
        var lookupInputs = new List<string>();

        for (int i = 0; i < inputArgs.Length; i++)
        {
            switch (inputArgs[i].ToLowerInvariant())
            {
                // Next item in list will be the game directory
                case "-gamedir":
                case "-datadir":
                case "-objectdir":
                    if (++i >= inputArgs.Length)
                    {
                        PrintUsage();
                        return 1;
                    }

                    lookupDataDirs.Add(inputArgs[i]);
                    break;
                // Next item in list will be the output directory
                case "-out":
                case "-outdir":
                case "-outputdir":
                    if (++i >= inputArgs.Length)
                    {
                        PrintUsage();
                        return 1;
                    }
                    Args.OutputDir = new DirectoryInfo(inputArgs[i]).FullName;
                    break;
                case "-pp":
                case "-preservepath":
                    Args.PreservePath = true;
                    break;
                case "-mt":
                case "-maxthreads":
                    if (++i >= inputArgs.Length)
                    {
                        PrintUsage();
                        return 1;
                    }

                    if (int.TryParse(inputArgs[i], out var mt) && mt >= 0)
                        Args.MaxThreads = mt;
                    else
                    {
                        Console.Error.WriteLine("Invalid number of threads {0}, defaulting to 1.", inputArgs[i]);
                        Args.MaxThreads = 1;
                    }
                    break;
                case "-sl":
                case "-splitlayer":
                case "-splitlayers":
                    Args.SplitLayers = true;
                    break;
                case "-loglevel":
                    if (++i >= inputArgs.Length)
                    {
                        PrintUsage();
                        return 1;
                    }

                    if (Enum.TryParse(inputArgs[i], true, out LogLevelEnum level))
                        HelperMethods.LogLevel = level;
                    else
                    {
                        Console.Error.WriteLine("Invalid log level {0}, defaulting to warn", inputArgs[i]);
                        HelperMethods.LogLevel = LogLevelEnum.Warning;
                    }
                    break;
                case "-usage":
                    PrintUsage();
                    return 1;
                case "-version":
                case "--version":
                    Console.WriteLine($"CryEngine Converter v{GetInformationalVersion()}");
                    Args.VersionRequested = true;
                    return 0;
                case "-smooth":
                    Args.Smooth = true;
                    break;
                case "-obj":
                case "-object":
                case "-wavefront":
                    Args.OutputWavefront = true;
                    break;
                case "-gltf":
                    Args.OutputGLTF = true;
                    break;
                case "-glb":
                    Args.OutputGLB = true;
                    break;
                case "-dae":
                case "-collada":
                    Args.OutputCollada = true;
                    break;
                case "-usd":
                case "-usda":
                    Args.OutputUSD = true;
                    break;
                case "-tif":
                case "-tiff":
                    Args.TiffTextures = true;
                    break;
                case "-png":
                    Args.PngTextures = true;
                    break;
                case "-embedtextures":
                    Args.EmbedTextures = true;
                    break;
                case "-unsplittextures":
                case "-ut":
                    Args.UnsplitTextures = true;
                    break;
                case "-tga":
                    Args.TgaTextures = true;
                    break;
                case "-notex":
                    Args.NoTextures = true;
                    break;
                case "-en":
                case "-excludenode":
                    if (++i >= inputArgs.Length)
                    {
                        PrintUsage();
                        return 1;
                    }
                    Args.ExcludeNodeNames.Add(inputArgs[i]);
                    break;
                case "-em":
                case "-excludemat":
                    if (++i >= inputArgs.Length)
                    {
                        PrintUsage();
                        return 1;
                    }
                    Args.ExcludeMaterialNames.Add(inputArgs[i]);
                    break;
                case "-es":
                case "-excludeshader":
                    if (++i >= inputArgs.Length)
                    {
                        PrintUsage();
                        return 1;
                    }
                    Args.ExcludeShaderNames.Add(inputArgs[i]);
                    break;
                case "-group":
                    Args.GroupMeshes = true;
                    break;
                case "-mtl":
                case "-mat":
                case "-material":
                    if (++i >= inputArgs.Length)
                    {
                        PrintUsage();
                        return 1;
                    }
                    Args.MaterialFile = inputArgs[i];
                    break;
                case "-infile":
                case "-inputfile":
                    if (++i >= inputArgs.Length)
                    {
                        PrintUsage();
                        return 1;
                    }
                    lookupInputs.Add(inputArgs[i]);
                    break;
                case "-noconflict":
                case "-noconflicts":
                    Args.NoConflicts = true;
                    break;
                case "-keepext":
                case "-keepextension":
                    Args.KeepExtension = true;
                    break;
                case "-anim":
                case "-animations":
                    Args.IncludeAnimations = true;
                    break;
                case "-animdb":
                    if (++i >= inputArgs.Length)
                    {
                        PrintUsage();
                        return 1;
                    }
                    Args.AnimationDatabases.Add(inputArgs[i]);
                    Args.IncludeAnimations = true;
                    break;
                default:
                    if (inputArgs[i].Length > 1 && inputArgs[i].StartsWith('@'))
                    {
                        var listFile = inputArgs[i][1..];
                        if (!File.Exists(listFile))
                        {
                            HelperMethods.Log(LogLevelEnum.Error, "List file does not exist: {0}", listFile);
                            return 1;
                        }
                        lookupInputs.AddRange(ReadListFile(listFile));
                    }
                    else
                        lookupInputs.Add(inputArgs[i]);
                    break;
            }
        }

        // Ensure we have a file to process
        if (!lookupInputs.Any())
        {
            PrintUsage();
            return 1;
        }

        if (Args.MaxThreads == 0)
            Args.MaxThreads = Environment.ProcessorCount;

        if (Args.Smooth)
            HelperMethods.Log(LogLevelEnum.Info, "Smoothing Faces");
        if (Args.GroupMeshes)
            HelperMethods.Log(LogLevelEnum.Info, "Grouping enabled");

        if (Args.NoTextures)
            HelperMethods.Log(LogLevelEnum.Info, "Skipping texture output");
        else if (Args.PngTextures)
            HelperMethods.Log(LogLevelEnum.Info, "Using PNG textures");
        else if (Args.TiffTextures)
            HelperMethods.Log(LogLevelEnum.Info, "Using TIF textures");
        else if (Args.TgaTextures)
            HelperMethods.Log(LogLevelEnum.Info, "Using TGA textures");
        if (Args.MaterialFile is not null)
            HelperMethods.Log(LogLevelEnum.Info, $"Using material file: {Args.MaterialFile}");

        if (Args.OutputWavefront)
            HelperMethods.Log(LogLevelEnum.Info, "Output format set to Wavefront (.obj)");
        if (Args.OutputCollada)
            HelperMethods.Log(LogLevelEnum.Info, "Output format set to COLLADA (.dae)");
        if (Args.OutputGLTF)
            HelperMethods.Log(LogLevelEnum.Info, "Output format set to glTF (.gltf)");
        if (Args.OutputGLB)
            HelperMethods.Log(LogLevelEnum.Info, "Output format set to glTF Binary (.glb)");
        if (Args.OutputUSD)
            HelperMethods.Log(LogLevelEnum.Info, "Output format set to USD (.usda)");

        if (Args.NoConflicts)
            HelperMethods.Log(LogLevelEnum.Info, "Prevent conflicts for mtl files enabled");
        if (Args.ExcludeNodeNames.Any())
            HelperMethods.Log(LogLevelEnum.Info, $"Skipping nodes starting with any of these names: {String.Join(", ", Args.ExcludeNodeNames)}");
        if (Args.ExcludeMaterialNames.Any())
            HelperMethods.Log(LogLevelEnum.Info, $"Skipping meshes using materials named: {String.Join(", ", Args.ExcludeMaterialNames)}");
        if (Args.IncludeAnimations)
            HelperMethods.Log(LogLevelEnum.Info, "Animation loading enabled");

        if (Args.OutputDir != null)
            HelperMethods.Log(LogLevelEnum.Info, "Output directory set to {0}", Args.OutputDir);

        foreach (var dirAndOptions in lookupDataDirs)
        {
            var foundAny = false;

            var dirAndOptionStrings = dirAndOptions.Split("?", 2);
            var dir = dirAndOptionStrings[0].Trim();
            var packFileSystemOptions = dirAndOptionStrings.Length == 2
                ? dirAndOptionStrings[1].Split('&').Select(x => x.Split('=', 2)).ToDictionary(x => x[0].ToLowerInvariant(), x => x.Length == 2 ? x[1] : string.Empty)
                : new Dictionary<string, string>();

            if (Directory.Exists(dir))
            {
                HelperMethods.Log(LogLevelEnum.Info, "Source [Filesystem]: {0}", dir);
                Args.DataDir = dir;
                Args.PackFileSystem.Add(new RealFileSystem(dir));
                foundAny = true;
            }

            foreach (var globbed in Args.PackFileSystem.Glob(dir))
            {
                if (globbed.EndsWith(WiiuStreamPackFileSystem.PackFileNameSuffix,
                        StringComparison.InvariantCultureIgnoreCase))
                {
                    HelperMethods.Log(LogLevelEnum.Info, "Source [Packfile]: {0}", globbed);
                    Args.DataDir = globbed;
                    Args.PackFileSystem.Add(new WiiuStreamPackFileSystem(Args.PackFileSystem.GetStream(globbed), packFileSystemOptions));
                    foundAny = true;
                }
            }

            if (!foundAny)
                HelperMethods.Log(LogLevelEnum.Warning, "No corresponding source directory exist: {0}", dir);
        }

        foreach (var input in lookupInputs)
        {
            var foundAny = false;
            foreach (var globbed in Args.PackFileSystem.Glob(input))
            {
                HelperMethods.Log(LogLevelEnum.Info, "Found input: {0}", globbed);
                Args.InputFiles.Add(globbed);
                foundAny = true;
            }

            if (!foundAny)
                HelperMethods.Log(LogLevelEnum.Warning, "No corresponding input file exist: {0}", input);
        }

        Args.ExcludeNodeNameRegexes.AddRange(Args.ExcludeNodeNames.Select(x => new Regex(x, RegexOptions.Compiled | RegexOptions.IgnoreCase)));
        Args.ExcludeMaterialNameRegexes.AddRange(Args.ExcludeMaterialNames.Select(x => new Regex(x, RegexOptions.Compiled | RegexOptions.IgnoreCase)));
        Args.ExcludeShaderNameRegexes.AddRange(Args.ExcludeShaderNames.Select(x => new Regex(x, RegexOptions.Compiled | RegexOptions.IgnoreCase)));

        // Default to USD format
        if (!Args.OutputCollada && !Args.OutputWavefront && !Args.OutputGLB && !Args.OutputGLTF && !Args.OutputUSD)
            Args.OutputUSD = true;

        return 0;
    }

    public static void PrintUsage()
    {
        Console.WriteLine();
        Console.WriteLine("cgf-converter <input>... [options]");
        Console.WriteLine("cgf-converter -usage | -version");
        Console.WriteLine();
        Console.WriteLine($"CryEngine Converter v{GetInformationalVersion()}");
        Console.WriteLine();
        Console.WriteLine("Input");
        Console.WriteLine("  <input>              .cgf .cga .chr .skin .anim .soc .caf .dba file(s), or leveldata.xml (terrain).");
        Console.WriteLine("                       Wildcards are allowed, e.g. *.cga. Repeat for more files.");
        Console.WriteLine("  @<listfile>          A UTF-8 text file of inputs, one per line. Blank lines and lines starting with # are ignored.");
        Console.WriteLine("                       In PowerShell, quote it: \"@files.txt\".");
        Console.WriteLine("  -infile <input>      Same as a bare <input> (also -inputfile).");
        Console.WriteLine("  -gamedir <dir>       The game's root folder, where the .pak files were extracted (it holds Objects/, Textures/...).");
        Console.WriteLine("                       Highly recommended: materials and textures are found relative to it. Defaults to the current");
        Console.WriteLine("                       folder. Repeatable. Older names: -objectdir, -datadir. Pack files may take options in the");
        Console.WriteLine("                       form some.pack.file?key=value&key2=value2.");
        Console.WriteLine("  -mtl <file>          Use this material file (or a comma-separated list) instead of the one the model names");
        Console.WriteLine("                       (also -mat, -material).");
        Console.WriteLine();
        Console.WriteLine("Output");
        Console.WriteLine("  -usd                 USD text (.usda), the default; Blender imports it natively (also -usda).");
        Console.WriteLine("  -gltf                glTF: a .gltf and .bin pair.");
        Console.WriteLine("  -glb                 Binary glTF, textures embedded (expect large files).");
        Console.WriteLine("  -dae                 Collada (also -collada).");
        Console.WriteLine("  -obj                 Wavefront (not supported; also -object, -wavefront).");
        Console.WriteLine("  -outputdir <dir>     Write output here instead of next to each input (also -out, -outdir).");
        Console.WriteLine("  -pp                  Recreate each input's folder path under the output folder (also -preservepath).");
        Console.WriteLine("  -noconflict          Append _out to output file names (also -noconflicts).");
        Console.WriteLine("  -keepext             Keep a .chr's or .skin's extension in its output names (model.chr.usda, and its clips");
        Console.WriteLine("                       model.chr_anim_<clip>.usda), apart from a model.cgf of the same name (also -keepextension).");
        Console.WriteLine();
        Console.WriteLine("Textures");
        Console.WriteLine("  -notex               Leave textures out of the output.");
        Console.WriteLine("  -ut                  Combine split DDS textures (*.dds.0, *.dds.1, ...) with DDS Unsplitter first");
        Console.WriteLine("                       (also -unsplittextures).");
        Console.WriteLine("  -png | -tif | -tga   Reference existing .png/.tif/.tga files instead of .dds (Collada, glTF text);");
        Console.WriteLine("                       -tiff works too.");
        Console.WriteLine("  -embedtextures       Embed textures in glTF text output. GLB always embeds them as PNG.");
        Console.WriteLine();
        Console.WriteLine("Filtering (regular expressions, case-insensitive; each repeatable)");
        Console.WriteLine("  -en <regex>          Skip nodes whose names match (also -excludenode).");
        Console.WriteLine("  -em <regex>          Skip meshes whose material names match (also -excludemat).");
        Console.WriteLine("  -es <regex>          Skip meshes whose material uses a matching shader (also -excludeshader).");
        Console.WriteLine();
        Console.WriteLine("Animation");
        Console.WriteLine("  -anim                Include animations: the .chrparams, and the .dba, .caf and .cal files it lists");
        Console.WriteLine("                       (also -animations). A model with several clips also gets one <model>_anim_<clip>.usda per clip.");
        Console.WriteLine("  -animdb <.dba|.caf>  Load only this animation database, or loose clip, instead of everything the .chrparams lists");
        Console.WriteLine("                       (game-relative or absolute). Repeatable; wildcards allowed, e.g.");
        Console.WriteLine("                       \"Animations/humans/male/male_combat*.dba\" or \"Animations/humans/male/cinematics/<cutscene>/*.caf\".");
        Console.WriteLine("                       Implies -anim. Each clip gets its own <model>_anim_<clip>.usda, even a lone one.");
        Console.WriteLine();
        Console.WriteLine("Other");
        Console.WriteLine("  -mt <n>              Convert up to n files at once; 0 (the default) uses every core (also -maxthreads).");
        Console.WriteLine("  -loglevel <level>    verbose, debug, info, warning, error, critical or none.");
        Console.WriteLine("  -sl                  Split terrain into its layers (glTF terrain only; also -splitlayer, -splitlayers).");
        Console.WriteLine("  -smooth, -group      Smooth faces; group meshes into one model (Wavefront only).");
        Console.WriteLine("  -usage               Print this text.");
        Console.WriteLine("  -version             Print the converter's version and exit (also --version).");
        Console.WriteLine();
    }

    /// <summary>Input paths from a UTF-8 list file: one per line, trimmed, skipping blank lines and # comments.</summary>
    private static IEnumerable<string> ReadListFile(string path) =>
        File.ReadLines(path, System.Text.Encoding.UTF8)
            .Select(line => line.Trim())
            .Where(line => line.Length > 0 && !line.StartsWith('#'));

    private static string GetInformationalVersion()
    {
        var entry = Assembly.GetEntryAssembly();
        var info = entry?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        return info ?? entry?.GetName().Version?.ToString() ?? "unknown";
    }
}
