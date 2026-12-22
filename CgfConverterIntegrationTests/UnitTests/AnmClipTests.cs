using System;
using System.IO;
using System.Linq;
using System.Numerics;
using CgfConverter;
using CgfConverter.CryEngineCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgfConverterTests.UnitTests;

/// <summary>
/// .anm clips (animated .cga parts: Crysis 3 doors and machines, MWO weapon recoil): one Node chunk per
/// part naming its position, rotation and scale controllers (0x826 keys), times in ticks.
/// </summary>
[TestClass]
[TestCategory("unit")]
public class AnmClipTests
{
    private static readonly AnmClip.Node Still = new("part", [], [], []);

    [TestMethod]
    public void ReadKeys_Bezier3KeysAreFortyBytes()
    {
        // Every scale track in Crysis 3's and MWO's .anm files: time, value, in and out tangents.
        var stream = new MemoryStream();
        var w = new BinaryWriter(stream);
        foreach (var (time, value) in new[] { (0, 1f), (8000, 2f) })
        {
            w.Write(time);
            for (var i = 0; i < 9; i++) w.Write(i < 3 ? value : 0.5f);
        }
        stream.Position = 0;

        var keys = ChunkController_826.ReadKeys(new BinaryReader(stream), CtrlType.BEZIER3, 2);

        CollectionAssert.AreEqual(new[] { (0, Vector3.One), (8000, new Vector3(2)) }, keys.Vec3Keys);
    }

    [TestMethod]
    public void Build_TicksAreFramesAndCentimetresMetres()
    {
        var node = Still with { Positions = [(0, new Vector3(0, 0, 100)), (320, new Vector3(0, 0, 250))] };

        var track = AnmClip.Build("fire", "x.anm", 160, 0, 2, [node]).BoneTracks.Values.Single();

        CollectionAssert.AreEqual(new[] { 0f, 2f }, track.PositionKeyTimes);
        CollectionAssert.AreEqual(new[] { new Vector3(0, 0, 1), new Vector3(0, 0, 2.5f) }, track.Positions);
    }

    [TestMethod]
    public void Build_RotationKeysAreAxisAnglesEachRelativeToTheOneBefore()
    {
        // The drill's pieces start at 120° and their next key turns them by 0°: they keep their angle.
        var quarter = new Quaternion(0, 0, 1, MathF.PI / 2);  // axis x, y, z, then the angle
        var node = Still with { Rotations = [(0, quarter), (160, quarter), (320, new Quaternion(0, 0, 1, 0))] };

        var rotations = AnmClip.Build("open", "x.anm", 160, 0, 2, [node]).BoneTracks.Values.Single().Rotations;

        var angles = rotations.Select(q => MathF.Round(2 * MathF.Acos(Math.Clamp(q.W, -1, 1)) * 180 / MathF.PI)).ToArray();
        CollectionAssert.AreEqual(new[] { 90f, 180f, 180f }, angles);
        Assert.AreEqual(1f, MathF.Abs(Vector3.Normalize(new Vector3(rotations[1].X, rotations[1].Y, rotations[1].Z)).Z), 1e-5);
    }

    [TestMethod]
    public void Build_RotationKeysTurnTheOtherWay()
    {
        // A key's angle is the inverse of the node's own rotation as its matrix gives it: in every .anm track
        // whose first key isn't 0° or 180°, 2,583 of them.
        var node = Still with { Rotations = [(0, new Quaternion(0, 0, 1, MathF.PI / 2))] };

        var rotation = AnmClip.Build("open", "x.anm", 160, 0, 0, [node]).BoneTracks.Values.Single().Rotations[0];

        var x = Vector3.Transform(Vector3.UnitX, rotation);
        Assert.AreEqual(0f, x.X, 1e-5);
        Assert.AreEqual(-1f, x.Y, 1e-5);
    }

    [TestMethod]
    public void Build_TheRangePicksTheClipOutOfTheTimeline()
    {
        // The drill machine's .anm files share one timeline: "opening" is frames 0..80 of it, "rotation" 80..300.
        var node = Still with { Positions = [(0, Vector3.Zero), (64000, Vector3.Zero)] };  // keys on to frame 400

        var clip = AnmClip.Build("rotation", "x.anm", 160, 80, 300, [node]);

        Assert.AreEqual((80, 300), (clip.StartFrame, clip.EndFrame));
    }

    [TestMethod]
    public void Build_WithoutARangeItLastsToItsLastKey()
    {
        var node = Still with { Positions = [(0, Vector3.Zero), (21600, Vector3.Zero)] };

        Assert.AreEqual(135, AnmClip.Build("open", "x.anm", 160, 0, 0, [node]).EndFrame);
    }

    [TestMethod]
    public void Build_TracksArePartsByName()
    {
        var clip = AnmClip.Build("open", "x.anm", 160, 0, 1, [Still with { Name = "door_left" }]);

        Assert.AreEqual("door_left", clip.ControllerIdToBoneName[clip.BoneTracks.Keys.Single()]);
    }

    [TestMethod]
    public void FromModel_ReadsAnAnmWhoseHeaderMiscountsItsChunks()
    {
        // The chunk count is at the chunk table; the old header's own count field is garbage in .anm files
        // (as in 0x744 .caf files), which sent the reader past the end of the file.
        var stream = new MemoryStream();
        var w = new BinaryWriter(stream);
        w.Write("CryTek\0\0"u8);
        w.Write(0xFFFF0000u);     // animation file
        w.Write(0x744u);
        w.Write(88);              // chunk table
        w.Write(999);             // garbage chunk count
        w.Write(0xCCCC000Eu);     // Timing 0x918 at 24
        w.Write(0x918u);
        w.Write(24);
        w.Write(1);
        w.Write(1f / 4800);
        w.Write(160);
        w.Write(new byte[32]);
        w.Write(0);
        w.Write(15);
        w.Write(1);               // the table: one chunk
        w.Write(0xCCCC000Eu);
        w.Write(0x918u);
        w.Write(24);
        w.Write(1);
        stream.Position = 0;

        var clip = AnmClip.FromModel(Model.FromStream("fire.anm", stream, true), "fire");

        Assert.AreEqual(15, clip.EndFrame);
    }

    [TestMethod]
    public void FromModel_ReadsAnAnmWithAHeaderlessBoneListOutOfOffsetOrder()
    {
        // 38 of the .anm files also carry bone data: their chunk table isn't in offset order, and the
        // bone name list (the last chunk) has no chunk header: it starts with its count.
        var stream = new MemoryStream();
        var w = new BinaryWriter(stream);
        w.Write("CryTek\0\0"u8);
        w.Write(0xFFFF0000u);
        w.Write(0x744u);
        w.Write(96);              // chunk table
        w.Write(999);
        w.Write(0xCCCC000Eu);     // Timing at 24
        w.Write(0x918u);
        w.Write(24);
        w.Write(1);
        w.Write(1f / 4800);
        w.Write(160);
        w.Write(new byte[32]);
        w.Write(0);
        w.Write(15);
        w.Write(2);               // bone names at 88, no header
        w.Write("a\0b\0"u8);
        w.Write(2);               // the table: bone names first
        foreach (var (type, version, offset, id) in new[] { (0xCCCC0005u, 0x745u, 88, 2), (0xCCCC000Eu, 0x918u, 24, 1) })
        {
            w.Write(type);
            w.Write(version);
            w.Write(offset);
            w.Write(id);
        }
        stream.Position = 0;

        var model = Model.FromStream("fire.anm", stream, true);

        Assert.AreEqual(15, AnmClip.FromModel(model, "fire").EndFrame);
        CollectionAssert.AreEqual(new[] { "a", "b" }, model.ChunkMap.Values.OfType<ChunkBoneNameList>().Single().BoneNames);
    }

    [TestMethod]
    public void Files_AreTheCgasNameThenTheClip()
    {
        // <cga>_<clip>.anm beside it (97% of Crysis 3's and MWO's); a lone <cga>.anm is its default clip,
        // and a clip of a longer-named .cga in the folder is that one's.
        var folder = new[] { "ltv.cga", "ltv_turret.cga", "ltv_door_open.anm", "ltv.anm", "ltv_turret_fire.anm",
                             "ltv_door_open.cga.bak", "tank_move.anm" }.Select(f => Path.Combine("dir", f)).ToArray();

        var clips = AnmClip.Files(Path.Combine("dir", "ltv.cga"), folder);

        CollectionAssert.AreEqual(new[] { ("default", Path.Combine("dir", "ltv.anm")), ("door_open", Path.Combine("dir", "ltv_door_open.anm")) },
                                  clips.ToArray());
    }
}
