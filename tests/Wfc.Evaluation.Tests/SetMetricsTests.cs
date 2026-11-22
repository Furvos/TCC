using System;
using System.Collections.Generic;
using Xunit;

namespace Wfc.Evaluation.Tests
{
    public class SetMetricsTests
    {
        // Grades 4×4 com borda de 1: área interna 2×2 (4 células, 1 janela 2×2).
        private static int[] Grid(int a, int b, int c, int d)
        {
            const int B = 9;
            return new[]
            {
                B, B, B, B,
                B, a, b, B,
                B, c, d, B,
                B, B, B, B,
            };
        }

        [Fact]
        public void Hamming_CountsOnlyInteriorCells()
        {
            var maps = new List<int[]> { Grid(0, 0, 0, 0), Grid(0, 0, 1, 1), Grid(1, 1, 1, 1) };
            // Pares: (0,1) 2 de 4 = 0,5; (0,2) 4 de 4 = 1; (1,2) 2 de 4 = 0,5 → média 2/3.
            Assert.Equal(2.0 / 3.0, SetMetrics.MeanPairwiseHamming(maps, 4, 4), 12);
            Assert.Equal(0.0, SetMetrics.MeanPairwiseHamming(new List<int[]> { Grid(1, 2, 3, 4), Grid(1, 2, 3, 4) }, 4, 4), 12);
        }

        [Fact]
        public void JensenShannon_IsZeroForEqualAndOneForDisjoint()
        {
            var p = SetMetrics.PatternDistribution2x2(Grid(0, 1, 2, 3), 4, 4);
            var q = SetMetrics.PatternDistribution2x2(Grid(3, 2, 1, 0), 4, 4);
            Assert.Single(p);
            Assert.Equal(0.0, SetMetrics.JensenShannon(p, p), 12);
            Assert.Equal(1.0, SetMetrics.JensenShannon(p, q), 12);

            // Metade dos padrões em comum: P = {a: 0,5, b: 0,5}, Q = {a: 0,5, c: 0,5} → JS = 0,5.
            var pa = new Dictionary<int, double> { [1] = 0.5, [2] = 0.5 };
            var qa = new Dictionary<int, double> { [1] = 0.5, [3] = 0.5 };
            Assert.Equal(0.5, SetMetrics.JensenShannon(pa, qa), 12);
        }

        [Fact]
        public void PatternDistribution_UsesOnlyInteriorWindows()
        {
            // Grade 5×4 com borda: área interna 3×2 → 2 janelas 2×2.
            const int B = 9;
            int[] g =
            {
                B, B, B, B, B,
                B, 0, 0, 0, B,
                B, 0, 0, 1, B,
                B, B, B, B, B,
            };
            var d = SetMetrics.PatternDistribution2x2(g, 5, 4);
            Assert.Equal(2, d.Count);
            foreach (var v in d.Values) Assert.Equal(0.5, v, 12);
        }

        [Fact]
        public void TileEntropy_KnownValues()
        {
            Assert.Equal(0.0, SetMetrics.TileEntropy(Grid(0, 0, 0, 0), 4, 4, 10), 12);
            Assert.Equal(1.0, SetMetrics.TileEntropy(Grid(0, 0, 1, 1), 4, 4, 10), 12);
            Assert.Equal(2.0, SetMetrics.TileEntropy(Grid(0, 1, 2, 3), 4, 4, 10), 12);
            Assert.Equal(1.5, SetMetrics.TileEntropy(Grid(0, 0, 1, 2), 4, 4, 10), 12);
        }
    }
}
