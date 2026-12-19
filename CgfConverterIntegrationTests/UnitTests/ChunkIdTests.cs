using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;
using CgfConverter.CryEngineCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgfConverterTests.UnitTests;

[TestClass]
[TestCategory("unit")]
public class ChunkIdTests
{
    [TestMethod]
    public void NextChunkId_IsUniqueAcrossThreads()
    {
        // Models convert in parallel, and 0x900 chunks all take their IDs from here.
        var ids = new ConcurrentBag<int>();

        Parallel.For(0, 200_000, _ => ids.Add(Chunk.NextChunkId()));

        Assert.AreEqual(200_000, ids.Distinct().Count());
    }
}
