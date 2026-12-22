using CgfConverter.Renderers;
using CgfConverter.Renderers.Collada;
using CgfConverter.Renderers.Gltf;
using CgfConverter.Renderers.USD;
using CgfConverter.Renderers.Wavefront;
using CgfConverter.Terrain;
using CgfConverter.Utilities;
using CgfConverter.Utils;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CgfConverter;

public class Program
{
    private readonly TaggedLogger Log = new("Program");
    private readonly Args _args;

    private Program(Args args)
    {
        _args = args;
    }

#if DEBUG
    public static int Main(string[] args)
#else
    public static async Task<int> Main(string[] args)
#endif
    {
        HelperMethods.LogLevel = LogLevelEnum.Info;
        HelperMethods.DebugLevel = LogLevelEnum.Debug;

        var customCulture = (CultureInfo)Thread.CurrentThread.CurrentCulture.Clone();
        customCulture.NumberFormat.NumberDecimalSeparator = ".";
        Thread.CurrentThread.CurrentCulture = customCulture;

        var argsHandler = new ArgsHandler();
        var numErrorsOccurred = argsHandler.ProcessArgs(args);
        if (numErrorsOccurred != 0)
            return numErrorsOccurred;
        if (argsHandler.Args.VersionRequested)
            return 0;

#if DEBUG
        return new Program(argsHandler.Args).Run();
#else
        return await new Program(argsHandler.Args).Run();
#endif
    }

#if DEBUG
    private int Run()
    {
        for (var i = 0; i < _args.InputFiles.Count; i++)
        {
            var inputFile = _args.InputFiles[i];
            Log.I(
                $"[{i + 1}/{_args.InputFiles.Count} {100f * i / _args.InputFiles.Count:0.00}%] " +
                inputFile);

            if (CryEngine.SupportsFile(inputFile))
                ExportSingleModel(inputFile);
            else if (CryTerrain.SupportsFile(inputFile))
                ExportSingleTerrain(inputFile);
            else
            {
                Console.WriteLine($"Failed: {inputFile}");
                Log.E("Unsupported file type: {0}", inputFile);
                continue;
            }

            Console.WriteLine($"Converted: {inputFile}");
        }

        Log.I("Finished.");

        return 0;
    }
#else
    private async Task<int> Run()
    {
        var workers = new Dictionary<Task, string>();
        var numErrorsOccurred = 0;

        for (var i = 0; i < _args.InputFiles.Count || workers.Any();)
        {
            while (workers.Count >= _args.MaxThreads || (workers.Any() && i == _args.InputFiles.Count))
            {
                var task = await Task.WhenAny(workers.Keys);
                if (!workers.Remove(task, out var finishedFile))
                    continue;
                if (!task.IsFaulted || task.Exception is null)
                {
                    Console.WriteLine($"Converted: {finishedFile}");
                    continue;
                }

                Console.WriteLine($"Failed: {finishedFile}");
                Log.E(task.Exception, "Failed to render: {0}", finishedFile);
                numErrorsOccurred++;
            }

            if (i >= _args.InputFiles.Count)
                continue;

            var inputFile = _args.InputFiles[i];
            Log.I("[{0}/{1} {2:0.00}%] {3}",
                i + 1, _args.InputFiles.Count, 100f * i / _args.InputFiles.Count, inputFile);

            if (CryEngine.SupportsFile(inputFile))
                workers.Add(Task.Run(() => ExportSingleModel(inputFile)), inputFile);
            else if (CryTerrain.SupportsFile(inputFile))
                workers.Add(Task.Run(() => ExportSingleTerrain(inputFile)), inputFile);
            else
            {
                // Say so, rather than counting it as rendered: a .cdf (assembled by the importer) wrote nothing
                Console.WriteLine($"Failed: {inputFile}");
                Log.E("Unsupported file type: {0}", inputFile);
                numErrorsOccurred++;
            }

            i++;
        }

        Log.I("Finished. Rendered {0} file(s)", _args.InputFiles.Count - numErrorsOccurred);
        if (numErrorsOccurred > 0)
            Log.E("Failed to convert {0} file(s).", numErrorsOccurred);

        return numErrorsOccurred;
    }
#endif

    private void ExportSingleModel(string inputFile)
    {
        var data = new CryEngine(
            inputFile,
            _args.PackFileSystem,
            new CryEngineOptions(_args.MaterialFile, _args.DataDir, _args.IncludeAnimations, _args.AnimationDatabases));

        data.ProcessCryengineFiles();

        var renderers = new List<IRenderer>();
        if (_args.OutputWavefront)
            renderers.Add(new WavefrontModelRenderer(_args, data));
        if (_args.OutputCollada)
            renderers.Add(new ColladaModelRenderer(_args, data));
        if (_args.OutputGLB || _args.OutputGLTF)
            renderers.Add(new GltfModelRenderer(_args, data));
        if (_args.OutputUSD)
            renderers.Add(new UsdRenderer(_args, data));

        RunRenderersAndThrowAggregateExceptionIfAny(renderers);
    }

    private void ExportSingleTerrain(string inputFile)
    {
        var data = new CryTerrain(inputFile, _args.PackFileSystem);

        var renderers = new List<IRenderer>();
        if (_args.OutputGLB || _args.OutputGLTF)
            renderers.Add(new GltfTerrainRenderer(_args, data));

        RunRenderersAndThrowAggregateExceptionIfAny(renderers);
    }

    private void RunRenderersAndThrowAggregateExceptionIfAny(IEnumerable<IRenderer> renderers)
    {
        var exceptions = new List<Exception>();
        foreach (var renderer in renderers)
        {
            try
            {
                renderer.Render();
            }
            catch (Exception e)
            {
                exceptions.Add(e);
            }
        }

        if (exceptions.Any())
            throw new AggregateException(exceptions);
    }
}
