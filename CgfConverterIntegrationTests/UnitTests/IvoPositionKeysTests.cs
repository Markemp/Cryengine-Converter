using CgfConverter.Models.Structs;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.IO;
using System.Numerics;

namespace CgfConverterTests.UnitTests;

[TestClass]
[TestCategory("unit")]
public class IvoPositionKeysTests
{
    private static BinaryReader Track(Vector3 scale, Vector3 offset, params ushort[] values)
    {
        var stream = new MemoryStream();
        var w = new BinaryWriter(stream);
        foreach (var v in new[] { scale, offset })
        {
            w.Write(v.X);
            w.Write(v.Y);
            w.Write(v.Z);
        }
        foreach (var value in values)
            w.Write(value);
        stream.Position = 0;
        return new BinaryReader(stream);
    }

    [TestMethod]
    public void SNormPacked_StoresEachActiveChannelsKeysTogether()
    {
        // The Hornet's front landing gear hinge (Landing_Gear.dba, compress clip): x inactive (FLT_MAX),
        // then every key's y, then every key's z. Interleaving them sent the gear's parts apart.
        var b = Track(new Vector3(float.MaxValue, 1, 1), new Vector3(5, 0, 0), 10, 11, 12, 20, 21, 22);

        var positions = IvoAnimationHelpers.ReadPositionKeys(b, 3, 0xC242);

        CollectionAssert.AreEqual(new[] { new Vector3(5, 10, 20), new Vector3(5, 11, 21), new Vector3(5, 12, 22) },
            positions);
    }

    [TestMethod]
    public void TimeHeader_MarksEachKeyedFrameInABitmask()
    {
        // Start and end frame, then one bit per frame from start to end, set where there is a key
        // (the Hornet's gear keys bunch up early; spacing them evenly tore its pistons apart mid-clip).
        var stream = new MemoryStream();
        var w = new BinaryWriter(stream);
        w.Write((ushort)10);
        w.Write((ushort)20);
        w.Write((ushort)0b100_0000_1011);  // frames 10, 11, 13, 20
        stream.Position = 0;

        var times = IvoAnimationHelpers.ReadTimeKeys(new BinaryReader(stream), 4, 0xC242);

        CollectionAssert.AreEqual(new[] { 10f, 11f, 13f, 20f }, times);
    }

    [TestMethod]
    public void SNormFull_StoresEachKeysChannelsTogether()
    {
        var b = Track(Vector3.One, Vector3.Zero, 1, 2, 3, 4, 5, 6);

        var positions = IvoAnimationHelpers.ReadPositionKeys(b, 2, 0xC142);

        CollectionAssert.AreEqual(new[] { new Vector3(1, 2, 3), new Vector3(4, 5, 6) }, positions);
    }
}
