using CgfConverter.Models;
using Extensions;
using System.IO;
using System.Numerics;
using static Extensions.BinaryReaderExtensions;

namespace CgfConverter.CryEngineCore;

public abstract class ChunkDataStream : Chunk // Contains data such as vertices, normals, etc.
{
    public uint Flags2 { get; set; } // not used, looks almost like a filler. Set to 257 for SC files
    public DatastreamType DataStreamType { get; set; } // type of data (vertices, normals, uv, etc)
    public int StreamIndex { get; set; } // stream index for multi-stream types (e.g. 0 = UV0, 1 = UV1)
    public uint NumElements { get; set; } // Number of data entries
    public uint BytesPerElement { get; set; } // Bytes per data entry

    public IDatastream? Data { get; protected set; }

    /// <summary>For 16-byte tangent streams: the normals CryEngine shades with, derived from tangent and bitangent.</summary>
    public Datastream<Vector3>? TangentNormals { get; protected set; }

    /// <summary>CryEngine's vertex normal: cross(tangent, bitangent), flipped where tangent.w (the handedness) is negative.
    /// Zero when the frame is degenerate.</summary>
    public static Vector3 NormalFromTangents(Quaternion tangent, Quaternion bitangent)
    {
        var normal = Vector3.Cross(new(tangent.X, tangent.Y, tangent.Z), new(bitangent.X, bitangent.Y, bitangent.Z));
        if (normal.LengthSquared() < 1e-12f)
            return Vector3.Zero;
        return Vector3.Normalize(normal) * (tangent.W < 0 ? -1 : 1);
    }

    protected void ReadTangentFrames(BinaryReader b, Quaternion[] tangents)
    {
        var normals = new Vector3[tangents.Length];
        for (int i = 0; i < tangents.Length; i++)
        {
            tangents[i] = b.ReadQuaternion(InputType.SNorm);
            normals[i] = NormalFromTangents(tangents[i], b.ReadQuaternion(InputType.SNorm));
        }
        TangentNormals = new Datastream<Vector3>(DatastreamType.NORMALS, NumElements, 12, normals);
    }

    public override string ToString() => $@"Chunk Type: {ChunkType}, ID: {ID:X}, Ver: {Version}, Datastream Type: {DataStreamType}, Number of Elements: {NumElements}, Bytes per Element: {BytesPerElement}";
}
