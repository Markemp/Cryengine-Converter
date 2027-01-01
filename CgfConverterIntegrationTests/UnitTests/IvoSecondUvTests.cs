using CgfConverter.CryEngineCore;
using CgfConverter.CryEngineCore.Chunks;
using CgfConverter.Models.Structs;
using CgfConverter.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;
using System.Numerics;

namespace CgfConverterTests.UnitTests;

[TestClass]
[TestCategory("unit")]
public class IvoSecondUvTests
{
    /// <summary>A mesh chunk of one vertex, holding the given streams.</summary>
    private static ChunkIvoSkinMesh Read(params (uint Type, byte[] Element)[] streams)
    {
        var stream = new MemoryStream();
        var w = new BinaryWriter(stream);
        w.Write(0);                                          // flags
        foreach (var value in new[] { 5, 1, 0, 0, 0 })       // flags 2, vertices, indices, submeshes, unknown
            w.Write(value);
        w.Write(new byte[2 * 24 + 4 + 92]);                  // two bounding boxes, vertex format, unknown
        foreach (var (type, element) in streams)
        {
            w.Write(type);
            w.Write(element.Length);
            w.Write(element);
            while (stream.Position % 8 != 0)
                w.Write((byte)0);
        }

        var chunk = new ChunkIvoSkinMesh_900 { MeshDetails = default!, MeshSubsets = [], Indices = default! };
        chunk.Load(new Model(), new ChunkHeader_746 { Size = (uint)stream.Length });
        chunk.Read(new EndiannessChangeableBinaryReader(stream));
        return chunk;
    }

    private static byte[] Halves(float u, float v) => [.. BitConverter.GetBytes((Half)u), .. BitConverter.GetBytes((Half)v)];

    // A quaternion whose third axis, the normal, is +x: a quarter turn about y
    private static readonly byte[] TangentFrame =
        [0, 0, .. BitConverter.GetBytes((short)23170), 0, 0, .. BitConverter.GetBytes((short)23170)];

    [TestMethod]
    public void SecondUvs_AreReadAsUvsAndLeaveTheNormalsAlone()
    {
        // Ship hulls keep a second UV map in 0x38A581FE. Read as packed normals, it took the place of the right ones.
        (uint, byte[]) tangents = (0xB95E9A1B, TangentFrame), uvs = (0x38A581FE, Halves(0.25f, -1.5f));

        foreach (var chunk in new[] { Read(tangents, uvs), Read(uvs, tangents) })
        {
            Assert.AreEqual(0.25f, chunk.UVs2!.Data[0].U);
            Assert.AreEqual(-1.5f, chunk.UVs2.Data[0].V);
            Assert.IsTrue(Vector3.Distance(Vector3.UnitX, chunk.Normals!.Data[0]) < 0.001f, $"{chunk.Normals.Data[0]}");
        }
    }

    [TestMethod]
    public void PackedNormals_AreStillRead()
    {
        // 15 bits each of x and y about 0x3FFF, z's sign in bit 30: all but the sign at 0 is -z
        var chunk = Read((0x9CF3F615, BitConverter.GetBytes(0x3FFFu | 0x3FFFu << 15 | 1u << 30)));

        Assert.IsNull(chunk.UVs2);
        Assert.AreEqual(-Vector3.UnitZ, chunk.Normals!.Data[0]);
    }
}
