using System;
using Wfc.Core.Layout;
using Wfc.Core.Solver;
using Wfc.Core.Tiles;
using Xunit;

namespace Wfc.Core.Tests
{
    /// <summary>Rodada de coerência (D-042, D-043): afinidade de vizinhança no WFC e tileset-v2.</summary>
    public class CoherenceTests
    {
        private static WfcResult Run(Tileset ts, int size, ulong seed, double affinity)
        {
            var anchors = AnchorSampler.Sample(seed, size, size);
            var layout = MapLayout.Create(size, size, anchors, ts.IndexOf("border"), ts.IndexOf("grass"));
            return new WfcSolver(ts, layout.Width, layout.Height)
                .Run(seed, layout.FixedTiles, null, new WfcOptions { NeighborAffinity = affinity });
        }

        /// <summary>Fração de células internas sem nenhuma vizinha (vizinhança de 4) com o mesmo módulo.</summary>
        private static double IsolatedFraction(Tileset ts, WfcResult r)
        {
            int border = ts.IndexOf("border"), n = 0, iso = 0, w = r.Width;
            var t = r.Tiles!;
            for (int y = 1; y < r.Height - 1; y++)
            for (int x = 1; x < w - 1; x++)
            {
                int c = y * w + x;
                if (t[c] == border) continue;
                n++;
                if (t[c - 1] != t[c] && t[c + 1] != t[c] && t[c - w] != t[c] && t[c + w] != t[c]) iso++;
            }
            return (double)iso / n;
        }

        [Fact]
        public void AffinityZero_IsIdenticalToDefaultOptions()
        {
            for (ulong seed = 1; seed <= 10; seed++)
            {
                var a = TestData.RunG1(32, seed);
                var b = Run(TestData.Tileset, 32, seed, 0);
                Assert.Equal(a.Tiles!, b.Tiles!);
            }
        }

        [Fact]
        public void Affinity_IsDeterministic()
        {
            for (ulong seed = 1; seed <= 10; seed++)
            {
                var a = Run(TestData.TilesetV2, 32, seed, 1);
                var b = Run(TestData.TilesetV2, 32, seed, 1);
                Assert.True(a.Success && b.Success);
                Assert.Equal(a.Tiles!, b.Tiles!);
            }
        }

        [Fact]
        public void Affinity_ReducesIsolatedCells()
        {
            double off = 0, on = 0;
            for (ulong seed = 1; seed <= 20; seed++)
            {
                off += IsolatedFraction(TestData.TilesetV2, Run(TestData.TilesetV2, 32, seed, 0));
                on += IsolatedFraction(TestData.TilesetV2, Run(TestData.TilesetV2, 32, seed, 1));
            }
            Assert.True(on < 0.7 * off, $"isoladas com afinidade {on / 20:P1} × sem {off / 20:P1}");
        }

        [Fact]
        public void Affinity_KeepsAdjacencyValid()
        {
            var ts = TestData.TilesetV2;
            for (ulong seed = 100; seed < 160; seed++)
            {
                var r = Run(ts, 32, seed, 1);
                if (!r.Success) continue;
                Assert.Equal(0, AdjacencyValidator.CountInvalidPairs(ts, r.Tiles!, r.Width, r.Height));
            }
        }

        [Fact]
        public void NegativeAffinity_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(TestData.Tileset, 16, 1, -1));
        }

        [Fact]
        public void TilesetV2_LoadsMoveCostAndRules()
        {
            var ts = TestData.TilesetV2;
            Assert.Equal(2, ts[ts.IndexOf("forest")].MoveCost);
            Assert.Equal(3, ts[ts.IndexOf("hill")].MoveCost);
            Assert.Equal(1, ts[ts.IndexOf("grass")].MoveCost);
            Assert.Equal(1, TestData.Tileset[TestData.Tileset.IndexOf("hill")].MoveCost); // v1: custo uniforme
            int bridge = ts.IndexOf("bridge"), grass = ts.IndexOf("grass");
            Assert.False(ts.Allows(bridge, Direction.Right, grass));
        }
    }
}
