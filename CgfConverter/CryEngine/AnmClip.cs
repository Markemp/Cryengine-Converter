using CgfConverter.CryEngineCore;
using CgfConverter.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;

namespace CgfConverter;

/// <summary>
/// .anm clips: the animation of a .cga's parts (Crysis 3 doors and machines, MWO weapon recoil). Each part
/// is a Node chunk naming its position, rotation and scale controllers (0x826 keys); times are ticks.
/// </summary>
internal static class AnmClip
{
    private const float CentimetresToMetres = 1f / 100;  // As the nodes' own translations (ChunkNode.VERTEX_SCALE)

    internal sealed record Node(string Name, IReadOnlyList<(int Time, Vector3 Value)> Positions,
                                IReadOnlyList<(int Time, Quaternion Value)> Rotations, IReadOnlyList<(int Time, Vector3 Value)> Scales);

    /// <summary>
    /// A clip of the parts' keys, in frames and metres. Rotation keys are axis-angle (x, y, z, angle), each
    /// relative to the key before it, as 3ds Max stores TCB rotations: composed in the part's own frame
    /// (real clips turn about one axis per track or by under 0.01 rad, so the order isn't confirmed), and
    /// turning the other way from the node matrices (each track's first key is the inverse of its node's
    /// rotation), so each rotation is the conjugate of the keys' composition. The
    /// Timing range picks the clip out of the keys (the drill machine's clips share one timeline: "opening"
    /// is frames 0..80, "rotation" 80..300); without one it lasts to its last key.
    /// </summary>
    internal static CafAnimation Build(string name, string filePath, int ticksPerFrame, int rangeStart, int rangeEnd, IEnumerable<Node> nodes)
    {
        var clip = new CafAnimation { Name = name, FilePath = filePath, TicksPerFrame = ticksPerFrame, StartFrame = rangeStart };
        float Frame(int ticks) => (float)ticks / ticksPerFrame;
        int last = 0;
        foreach (var node in nodes)
        {
            var rotations = new List<Quaternion>();
            var rotation = Quaternion.Identity;
            foreach (var (_, key) in node.Rotations)
            {
                if (key.W != 0)
                    rotation = Quaternion.Normalize(rotation * Quaternion.CreateFromAxisAngle(Vector3.Normalize(new Vector3(key.X, key.Y, key.Z)), key.W));
                rotations.Add(Quaternion.Conjugate(rotation));
            }
            var id = CryEngine.ComputeBoneNameCrc32(node.Name);
            clip.ControllerIdToBoneName[id] = node.Name;
            clip.BoneTracks[id] = new BoneTrack
            {
                ControllerId = id,
                PositionKeyTimes = node.Positions.Select(k => Frame(k.Time)).ToList(),
                Positions = node.Positions.Select(k => k.Value * CentimetresToMetres).ToList(),
                RotationKeyTimes = node.Rotations.Select(k => Frame(k.Time)).ToList(),
                Rotations = rotations,
                ScaleKeyTimes = node.Scales.Select(k => Frame(k.Time)).ToList(),
                Scales = node.Scales.Select(k => k.Value).ToList(),
            };
            foreach (var t in node.Positions.Select(k => k.Time).Concat(node.Rotations.Select(k => k.Time)).Concat(node.Scales.Select(k => k.Time)))
                last = Math.Max(last, (int)Math.Ceiling(Frame(t)));
        }
        clip.EndFrame = rangeEnd > rangeStart ? rangeEnd : last;
        return clip;
    }

    /// <summary>A clip read from an .anm file's chunks.</summary>
    internal static CafAnimation FromModel(Model anm, string name)
    {
        var chunks = anm.ChunkMap.Values;
        var timing = chunks.OfType<ChunkTimingFormat>().FirstOrDefault();
        var controllers = chunks.OfType<ChunkController_826>().ToDictionary(c => c.ID);
        ChunkController_826? Get(int id) => controllers.GetValueOrDefault(id);
        var nodes = chunks.OfType<ChunkNode>().Select(n => new Node(
            n.Name,
            Get(n.PosCtrlID)?.Vec3Keys ?? [],
            Get(n.RotCtrlID)?.QuatKeys ?? [],
            Get(n.SclCtrlID)?.Vec3Keys ?? []));
        return Build(name, anm.FileName ?? name, timing?.TicksPerFrame ?? 160, timing?.GlobalRange.Start ?? 0,
                     timing?.GlobalRange.End ?? 0, nodes);
    }

    /// <summary>
    /// A .cga's clips in its folder, by clip name: &lt;cga&gt;_&lt;clip&gt;.anm, and a lone &lt;cga&gt;.anm
    /// as "default". A clip whose name starts with a longer-named .cga in the folder is that one's.
    /// </summary>
    internal static List<(string Clip, string Path)> Files(string cga, IEnumerable<string> folderFiles)
    {
        var files = folderFiles.ToList();
        var stem = Path.GetFileNameWithoutExtension(cga);
        var others = files.Where(f => f.EndsWith(".cga", StringComparison.OrdinalIgnoreCase))
                          .Select(f => Path.GetFileNameWithoutExtension(f))
                          .Where(s => s.Length > stem.Length && s.StartsWith(stem + "_", StringComparison.OrdinalIgnoreCase))
                          .ToList();
        var clips = new List<(string Clip, string Path)>();
        foreach (var file in files.Where(f => f.EndsWith(".anm", StringComparison.OrdinalIgnoreCase)))
        {
            var name = Path.GetFileNameWithoutExtension(file);
            if (name.Equals(stem, StringComparison.OrdinalIgnoreCase))
                clips.Add(("default", file));
            else if (name.StartsWith(stem + "_", StringComparison.OrdinalIgnoreCase)
                     && !others.Any(o => name.StartsWith(o + "_", StringComparison.OrdinalIgnoreCase)))
                clips.Add((name[(stem.Length + 1)..], file));
        }
        return clips.OrderBy(c => c.Clip, StringComparer.OrdinalIgnoreCase).ToList();
    }
}
