using System;
using Wfc.Core.Numerics;
using Wfc.Core.Random;
using Xunit;

namespace Wfc.Core.Tests
{
    public class PrngAndMathTests
    {
        [Fact]
        public void Pcg32_MatchesReferenceImplementation()
        {
            // Saída de pcg32_srandom_r(42, 54) da implementação de referência em C (pcg-random.org).
            var rng = new Pcg32(42, 54);
            uint[] expected = { 0xa15c02b7, 0x7b47f409, 0xba1d3330, 0x83d2f293, 0xbfa4784b, 0xcbed606e };
            foreach (uint e in expected) Assert.Equal(e, rng.NextUInt());
        }

        [Fact]
        public void Pcg32_NextIntAndNextDouble_StayInRange()
        {
            var rng = new Pcg32(7, 1);
            var counts = new int[7];
            for (int i = 0; i < 70_000; i++)
            {
                int v = rng.NextInt(7);
                Assert.InRange(v, 0, 6);
                counts[v]++;
                double d = rng.NextDouble();
                Assert.True(d >= 0.0 && d < 1.0);
            }
            foreach (int c in counts) Assert.InRange(c, 9_500, 10_500); // uniforme (esperado 10 000)
        }

        [Fact]
        public void Pcg32_DifferentStreams_GiveDifferentSequences()
        {
            var a = new Pcg32(123, SeedStreams.Anchors);
            var b = new Pcg32(123, SeedStreams.Wfc);
            Assert.False(a.NextUInt() == b.NextUInt() && a.NextUInt() == b.NextUInt());
        }

        [Fact]
        public void DetMath_Log_MatchesSystemMath()
        {
            double maxRel = 0;
            var rng = new Pcg32(1, 1);
            for (int i = 0; i < 100_000; i++)
            {
                double x = Math.Exp(rng.NextDouble() * 60 - 30); // 1e-13 … 1e13
                double rel = Math.Abs(DetMath.Log(x) - Math.Log(x)) / Math.Max(1e-300, Math.Abs(Math.Log(x)));
                if (Math.Abs(Math.Log(x)) > 1e-3) maxRel = Math.Max(maxRel, rel);
            }
            Assert.True(maxRel < 1e-14, $"erro relativo máximo {maxRel}");
            Assert.Equal(0.0, DetMath.Log(1.0), 15);
            Assert.Equal(Math.Log(30.0), DetMath.Log(30.0), 14);
        }
    }
}
