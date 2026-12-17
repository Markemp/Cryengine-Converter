using System.Diagnostics;
using System.IO;
using System;
using CgfConverter.CryXmlB;
using CgfConverter.Models.Materials;
using System.Collections.Generic;
using System.Formats.Tar;

namespace CgfConverter.Utils;

public static class MaterialUtilities
{
    private static readonly TaggedLogger Log = new(nameof(MaterialUtilities));

    /// <summary>
    /// Rewrites texture paths written relative to the .mtl ("./x.tif", "../x.tif", common in KCD2)
    /// as paths from the .mtl's folder, so renderers resolve them like game-root paths.
    /// </summary>
    public static void ResolveRelativeTextures(Material material, string mtlPath) =>
        ResolveRelativeTextures(material, Path.GetDirectoryName(mtlPath) ?? "", new HashSet<Material>(ReferenceEqualityComparer.Instance));

    private static void ResolveRelativeTextures(Material material, string mtlDir, HashSet<Material> visited)
    {
        if (!visited.Add(material))
            return; // a basic material is its own submaterial

        foreach (var texture in material.Textures ?? [])
        {
            if (texture.File is not null)
                texture.File = RelativeToMtl(texture.File, mtlDir) ?? texture.File;
        }

        foreach (var sub in material.SubMaterials ?? [])
        {
            if (sub is not null)
                ResolveRelativeTextures(sub, mtlDir, visited);
        }
    }

    private static string? RelativeToMtl(string file, string mtlDir)
    {
        var rel = file.Replace('\\', '/');
        if (!rel.StartsWith("./") && !rel.StartsWith("../"))
            return null;

        var dir = mtlDir;
        for (; rel.StartsWith("../"); rel = rel[3..])
            dir = Path.GetDirectoryName(dir) ?? "";

        return Path.Combine(dir, rel.StartsWith("./") ? rel[2..] : rel);
    }

    public static Material? FromFile(string path, string? materialName, string? objectDir = null) =>
        FromStream(new FileStream(path, FileMode.Open, FileAccess.Read), materialName, objectDir, true);

    public static Material FromStream(Stream stream, string? materialName, string? objectDir = null, bool closeAfter = false)
    {
        try
        {
            var materialsBase = CryXmlSerializer.ExtractMaterials(stream, leaveOpen: true);
            var material = CryXmlSerializer.Deserialize<Material>(stream, closeAfter);
            List<MatLayers> matLayers = [];

            // For basic materials, add the material to submaterials so that all materials are consistent.
            if (material.SubMaterials is null)
            {
                material.Name = materialName;
                material.SubMaterials = new Material[1];
                material.SubMaterials[0] = material;
            }

            var fullMats = new List<Material>();

            for (int i = 0; i < materialsBase.Count; i++)
            {
                var mat = materialsBase[i];
                if (mat is MaterialRef)
                {
                    // read the material from the reference.
                    var matfile = Path.ChangeExtension(mat.Name!, ".mtl");
                    var matfileName = Path.GetFileNameWithoutExtension(matfile);
                    if (objectDir is not null)
                        matfile = Path.Combine(objectDir, matfile);
                    var refMat = CryXmlSerializer.Deserialize<Material>(new FileStream(matfile, FileMode.Open, FileAccess.Read), closeAfter);
                    refMat.Name = matfileName;
                    fullMats.Add(refMat);
                }
                else
                {
                    Material mat1 = (materialsBase[i] as Material)!;

                    // Add MatLayers
                    fullMats.Add(mat1);
                    // Some materials declare an empty <MatLayers/> — Layers is null in that case.
                    if (mat1.MatLayers?.Layers is { Length: > 0 } layers)
                    {
                        mat1.SubMaterials = new Material[layers.Length];

                        int index = 0;
                        foreach (var layer in layers)
                        {
                            if (objectDir is not null && layer.Path is not null)
                            {
                                var layerFileName = Path.Combine(objectDir, layer.Path);
                                try
                                {
                                    var layerMat = CryXmlSerializer.Deserialize<Material>(
                                        new FileStream(layerFileName,
                                            FileMode.Open,
                                            FileAccess.Read),
                                        closeAfter);
                                    layerMat.Name = Path.GetFileNameWithoutExtension(layer.Name);
                                    mat1.SubMaterials[index] = layerMat;
                                }
                                catch
                                {
                                    Debug.WriteLine($"Failed to deserialize layer material from {layerFileName}");
                                }
                            }
                            index++;
                        }
                    }
                }
            }

            if (fullMats is not null && fullMats.Count != 0)
                material.SubMaterials = fullMats.ToArray();

            return material;
        }
        catch (Exception ex)
        {
            Log.W("Failed to deserialize material '{0}': {1}", materialName ?? "(unnamed)", ex.Message);
            return CreateDefaultMaterial(materialName ?? "default_mat");
        }
        finally
        {
            if (closeAfter)
                stream.Close();
        }
    }

    public static Material CreateDefaultMaterial(string materialName, string diffuse = "0.5,0.5,0.5") =>
        new()
        {
            Name = materialName,
            Diffuse = diffuse,
            Specular = "1.0,1.0,1.0",
            Shininess = 0.2,
            Opacity = "1.0",
            Textures = []
        };
}
