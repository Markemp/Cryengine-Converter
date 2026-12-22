using Extensions;
using System.Collections.Generic;
using System.IO;
using System.Numerics;

namespace CgfConverter.CryEngineCore;

/// <summary>
/// Controller chunk version 0x826 — TCB/Bezier (Far Cry / CE1–3 era).
///
/// Header (16 bytes after standard chunk header):
///   uint32  type         // CtrlType enum — selects key struct
///   int32   numKeys
///   uint32  nFlags
///   uint32  controllerId // CRC32 of bone name
///
/// Key structs selected by type:
///   Vec3 types  (TBC3/LINEAR3/BEZIER3)  → CryTCB3Key: {int32 time; Vec3 val; float t,c,b,ein,eout;}   36 bytes
///   Quat types  (TBCQ/LINEARQ/BEZIERQ)  → CryTCBQKey: {int32 time; Quat val; float t,c,b,ein,eout;}   40 bytes
///   Float types (TBC1/LINEAR1/BEZIER1)  → CryTCB1Key: {int32 time; float val; float t,c,b,ein,eout;}  28 bytes
///
/// Note: 826 is not currently wired up in CryEngine.cs (Far Cry/CE1–3 era only).
/// </summary>
internal sealed class ChunkController_826 : ChunkController
{
    public CtrlType ControllerType { get; internal set; }
    public int NumKeys { get; internal set; }
    public uint ControllerFlags { get; internal set; }
    public uint ControllerID { get; internal set; }

    /// <summary>Vec3 keyframes (TBC3/LINEAR3/BEZIER3). TCB params are read and discarded.</summary>
    public List<(int Time, Vector3 Value)> Vec3Keys { get; internal set; } = [];

    /// <summary>Quaternion keyframes (TBCQ/LINEARQ/BEZIERQ). TCB params are read and discarded.</summary>
    public List<(int Time, Quaternion Value)> QuatKeys { get; internal set; } = [];

    /// <summary>Scalar keyframes (TBC1/LINEAR1/BEZIER1). TCB params are read and discarded.</summary>
    public List<(int Time, float Value)> FloatKeys { get; internal set; } = [];

    public override string ToString() =>
        $"Chunk Type: {ChunkType}, ID: {ID:X}, NumKeys: {NumKeys}, Controller ID: {ControllerID:X}, Controller Type: {ControllerType}, Flags: {ControllerFlags}";

    public override void Read(BinaryReader b)
    {
        base.Read(b);

        ControllerType = (CtrlType)b.ReadUInt32();
        NumKeys = b.ReadInt32();
        ControllerFlags = b.ReadUInt32();
        ControllerID = b.ReadUInt32();

        var keys = ReadKeys(b, ControllerType, NumKeys);
        Vec3Keys = keys.Vec3Keys;
        QuatKeys = keys.QuatKeys;
        FloatKeys = keys.FloatKeys;
    }

    internal sealed record Keys(List<(int Time, Vector3 Value)> Vec3Keys, List<(int Time, Quaternion Value)> QuatKeys,
                                List<(int Time, float Value)> FloatKeys);

    /// <summary>A controller's keys, by its type. Only the value is kept: TCB params and Bezier tangents
    /// are read and discarded.</summary>
    internal static Keys ReadKeys(BinaryReader b, CtrlType type, int count)
    {
        var keys = new Keys([], [], []);
        // Bytes after the time and value: 5 TCB floats; Bezier3's in and out tangents (6 floats: every
        // scale track in Crysis 3's and MWO's .anm files is 40 bytes a key)
        var (extra, size) = type switch
        {
            CtrlType.TBC3 or CtrlType.LINEAR3 => (5, 3),
            CtrlType.BEZIER3 => (6, 3),
            CtrlType.TBCQ or CtrlType.LINEARQ or CtrlType.BEZIERQ => (5, 4),
            CtrlType.TBC1 or CtrlType.LINEAR1 or CtrlType.BEZIER1 => (5, 1),
            _ => (0, 0),  // NONE, CRYBONE, BSPLINE*: not seen in practice
        };
        for (int i = 0; size > 0 && i < count; i++)
        {
            int time = b.ReadInt32();
            if (size == 3) keys.Vec3Keys.Add((time, b.ReadVector3()));
            else if (size == 4) keys.QuatKeys.Add((time, b.ReadQuaternion()));
            else keys.FloatKeys.Add((time, b.ReadSingle()));
            for (int e = 0; e < extra; e++) b.ReadSingle();
        }
        return keys;
    }
}
