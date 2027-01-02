using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.RegularExpressions;
using CgfConverter.Models.Materials;
using CgfConverter.Models.Structs;
using Extensions;

namespace CgfConverter.Renderers;

internal static class RendererUtilities
{
    private static int _counter;

    /// <summary>A VertsUVs vertex in model space. Star Citizen packs it into -1..1 of a box (its half size
    /// and centre); other games (KCD2) store it in units.</summary>
    internal static Vector3 UnpackVertex(Vector3 stored, bool packed, Vector3 halfSize, Vector3 center) =>
        packed ? stored * halfSize + center : stored;

    /// <summary>Whether a material's vertex colours hold the UVs of its decal map (Star Citizen's outfits).
    /// Those that keep wear and dirt there have no room for them.</summary>
    internal static bool HasDecalUvs(Material? material) =>
        material?.Shader?.Equals("LayerBlend_V2", StringComparison.OrdinalIgnoreCase) == true &&
        material.StringGenMask?.Split('%') is { } flags &&
        flags.Contains("DECALS") && !flags.Contains("WEAR_DIRT_AO_VERTEX");

    /// <summary>The decal UV in a vertex colour: blue, green and red are two 12-bit numbers, U then V,
    /// each from -2.5 to 1.5 (V upwards, so stored here from -0.5 to 3.5 down).</summary>
    internal static UV UnpackDecalUv(IRGBA color)
    {
        static int Byte(float channel) => (int)MathF.Round(channel * 255);
        int packed = Byte(color.R) | Byte(color.G) << 8 | Byte(color.B) << 16;
        return new((packed >> 12) / 1024f - 2.5f, (packed & 0xFFF) / 1024f - 0.5f);
    }

    /// <summary>The submaterial a subset's MatID means: a .mtl without submaterials (read as its own only one) is
    /// the material of all of them.</summary>
    internal static int SubmaterialIndex(Material? material, int matId) =>
        material?.SubMaterials is [var only] && ReferenceEquals(only, material) ? 0 : matId;

    /// <summary>Each face's body zone, for a Star Citizen body or outfit cut into the pieces the game hides under
    /// other clothes (a zone is the subset's NodeParentIndex, its place in the file's order of zone names, which
    /// aren't stored); null for a mesh in one piece.</summary>
    internal static List<int>? FaceZones(IReadOnlyCollection<MeshSubset> subsets)
    {
        if (subsets.Select(x => x.NodeParentIndex).Distinct().Count() < 2)
            return null;
        return [.. subsets.SelectMany(x => Enumerable.Repeat((int)(x.NodeParentIndex ?? 0), x.NumIndices / 3))];
    }

    internal static FileInfo FormatOutputFileName(
        this Args args,
        string extension,
        string referenceName,
        string? layerName = null)
    {
        var dirName = Path.GetDirectoryName(referenceName);
        var modelDir = string.IsNullOrEmpty(dirName) ? "." : dirName;
        var outputDir = Path.GetFullPath(string.IsNullOrWhiteSpace(args.OutputDir) ? modelDir : args.OutputDir);

        if (args.PreservePath)
        {
            var preserveDir = Path.GetDirectoryName(referenceName) ?? "";

            // Remove drive letter if necessary
            if (Path.IsPathRooted(preserveDir))
                preserveDir = preserveDir[Path.GetPathRoot(preserveDir)!.Length..];

            // Prevent traversing above output directory
            outputDir = Path.Join(outputDir, FileHandlingExtensions.CombineAndNormalizePath(preserveDir));
        }

        var outputFile = args.KeepExtension && IsSkinned(referenceName)
            ? Path.GetFileName(referenceName)
            : Path.GetFileNameWithoutExtension(referenceName);
        if (string.IsNullOrWhiteSpace(outputFile))
            outputFile = $"CryConv_{DateTime.Now.Ticks:X}_{_counter++}";
        else
            outputFile += args.NoConflicts ? "_out" : "";

        if (!string.IsNullOrWhiteSpace(layerName))
            outputFile += "." + Regex.Replace(layerName, "[<>:\\\\\"/\\|\\?\\*]", "_");

        outputFile += extension;

        Directory.CreateDirectory(outputDir);

        return new FileInfo(Path.Combine(outputDir, outputFile));
    }

    private static bool IsSkinned(string fileName) =>
        Path.GetExtension(fileName).ToLowerInvariant() is ".chr" or ".skin";

    internal static bool IsNodeNameExcluded(this Args args, string nodeName) =>
        args.ExcludeNodeNameRegexes.Any(x => x.IsMatch(nodeName));

    internal static bool IsMaterialExcluded(this Args args, Material material) =>
        (material.Name is not null && args.IsMeshMaterialExcluded(material.Name))
        || (material.Shader is not null && args.IsMeshMaterialShaderExcluded(material.Shader));

    internal static bool IsMeshMaterialExcluded(this Args args, string materialName) =>
        args.ExcludeMaterialNameRegexes.Any(x => x.IsMatch(materialName));

    internal static bool IsMeshMaterialShaderExcluded(this Args args, string shaderName) =>
        args.ExcludeShaderNameRegexes.Any(x => x.IsMatch(shaderName));
}
