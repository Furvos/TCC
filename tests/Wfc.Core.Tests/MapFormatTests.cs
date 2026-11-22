using Wfc.Core.Layout;
using Wfc.IO;
using Xunit;

namespace Wfc.Core.Tests
{
    public class MapFormatTests
    {
        [Fact]
        public void MapDocument_RoundTrips()
        {
            var ts = TestData.Tileset;
            var layout = TestData.Layout(32, 5);
            var r = new Wfc.Core.Solver.WfcSolver(ts, layout.Width, layout.Height).Run(5, layout.FixedTiles);
            var doc = MapDocumentFactory.FromResult(ts, layout, r, new MapMetadata { Group = "G1", SeedBase = 5, Config = "test" });
            doc.Path = new System.Collections.Generic.List<GridPoint> { layout.Spawn, layout.Goal };
            doc.ViolationCells["river"] = new System.Collections.Generic.List<GridPoint> { new GridPoint(3, 4) };
            doc.Metadata.Violations["river"] = 1;

            string json = MapDocumentJson.Write(doc);
            var back = MapDocumentJson.Read(json);

            Assert.Equal(1, back.SchemaVersion);
            Assert.Equal(34, back.Width);
            Assert.Equal(layout.Spawn, back.Spawn);
            Assert.Equal(layout.Goal, back.Goal);
            Assert.Equal(10, back.TileTable.Count);
            Assert.Equal("mountain", back.TileTable[3].Name);
            Assert.False(back.TileTable[3].Navigable);
            for (int y = 0; y < layout.Height; y++)
            for (int x = 0; x < layout.Width; x++)
                Assert.Equal(r.Tiles![y * layout.Width + x], back.Tiles![y][x]);
            Assert.Equal(2, back.Path!.Count);
            Assert.Equal(new GridPoint(3, 4), back.ViolationCells["river"][0]);
            Assert.Equal(1.0, back.Metadata.Violations["river"], 9);
            Assert.Equal(r.Backtracks, back.Metadata.Generator.Backtracks);
            Assert.Equal(MapDocumentJson.Write(back), json); // escrita estável
        }

        [Fact]
        public void MapDocument_RejectsOtherSchemaVersion()
        {
            Assert.Throws<System.IO.InvalidDataException>(() => MapDocumentJson.Read("{\"schemaVersion\": 2}"));
        }
    }
}
