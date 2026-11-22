using System;
using Wfc.Core.Layout;
using Wfc.Core.Tiles;
using Xunit;

namespace Wfc.Core.Tests
{
    public class TilesetAndLayoutTests
    {
        [Fact]
        public void ApprovedTileset_LoadsWithSpecMatrix()
        {
            var ts = TestData.Tileset;
            Assert.Equal(10, ts.Count);
            Assert.Equal(0.0, ts[ts.IndexOf("border")].Weight, 9);

            // Pontos da matriz da SPEC 1.1.
            Assert.True(ts.Allows(ts.IndexOf("grass"), Direction.Right, ts.IndexOf("bridge")));
            Assert.True(ts.Allows(ts.IndexOf("hill"), Direction.Up, ts.IndexOf("mountain")));
            Assert.False(ts.Allows(ts.IndexOf("mountain"), Direction.Left, ts.IndexOf("grass")));
            Assert.False(ts.Allows(ts.IndexOf("bridge"), Direction.Down, ts.IndexOf("bridge")));
            Assert.False(ts.Allows(ts.IndexOf("lake"), Direction.Right, ts.IndexOf("grass")));
            Assert.False(ts.Allows(ts.IndexOf("sand"), Direction.Right, ts.IndexOf("river")));

            // Simétrica e igual nas quatro direções; border aceita tudo.
            int border = ts.IndexOf("border");
            for (int a = 0; a < ts.Count; a++)
            {
                Assert.True(ts.Allows(border, Direction.Right, a));
                for (int b = 0; b < ts.Count; b++)
                for (int d = 1; d < Direction.Count; d++)
                {
                    Assert.Equal(ts.Allows(a, 0, b), ts.Allows(a, d, b));
                    Assert.Equal(ts.Allows(a, d, b), ts.Allows(b, d, a));
                }
            }
        }

        [Fact]
        public void Tileset_RejectsInconsistentRules()
        {
            var tiles = new[] { new TileInfo("a", "", true, 0, 1), new TileInfo("b", "", true, 0, 1) };
            var compat = new ulong[4][];
            for (int d = 0; d < 4; d++) compat[d] = new ulong[2];
            compat[Direction.Right][0] = 0b10; // b à direita de a, sem a à esquerda de b
            Assert.Throws<ArgumentException>(() => new Tileset(tiles, compat));
        }

        [Theory]
        [InlineData(32)]
        [InlineData(64)]
        public void Anchors_FollowSpec(int size)
        {
            for (ulong seed = 0; seed < 500; seed++)
            {
                var a = AnchorSampler.Sample(seed, size, size);
                Assert.True(a.Spawn.ManhattanTo(a.Goal) >= size / 2);
                Assert.InRange(a.Spawn.X, 0, size - 1);
                Assert.InRange(a.Goal.Y, 0, size - 1);
                bool oppositeX = (a.Spawn.X < size / 2) != (a.Goal.X < size / 2);
                bool oppositeY = (a.Spawn.Y < size / 2) != (a.Goal.Y < size / 2);
                Assert.True(oppositeX || oppositeY);

                var again = AnchorSampler.Sample(seed, size, size);
                Assert.Equal(a.Spawn, again.Spawn);
                Assert.Equal(a.Goal, again.Goal);
            }
        }

        [Fact]
        public void Layout_HasBorderRingAndAnchors()
        {
            var layout = TestData.Layout(32, 11);
            var ts = TestData.Tileset;
            Assert.Equal(34, layout.Width);
            int border = ts.IndexOf("border"), grass = ts.IndexOf("grass");
            for (int y = 0; y < layout.Height; y++)
            for (int x = 0; x < layout.Width; x++)
            {
                bool ring = x == 0 || y == 0 || x == layout.Width - 1 || y == layout.Height - 1;
                int f = layout.FixedTiles[y * layout.Width + x];
                if (ring) Assert.Equal(border, f);
                else if (new GridPoint(x, y).Equals(layout.Spawn) || new GridPoint(x, y).Equals(layout.Goal)) Assert.Equal(grass, f);
                else Assert.Equal(-1, f);
            }
        }
    }
}
