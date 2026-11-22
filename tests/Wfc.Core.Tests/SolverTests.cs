using System.Linq;
using Wfc.Core.Random;
using Wfc.Core.Solver;
using Wfc.Core.Tiles;
using Xunit;

namespace Wfc.Core.Tests
{
    public class SolverTests
    {
        [Fact]
        public void SameSeed_ProducesIdenticalMap()
        {
            var solver = new WfcSolver(TestData.Tileset, 34, 34);
            for (ulong seed = 1; seed <= 20; seed++)
            {
                var a = TestData.RunG1(32, seed, solver);
                var b = TestData.RunG1(32, seed); // outra instância do solver
                Assert.True(a.Success && b.Success);
                Assert.Equal(a.Tiles!, b.Tiles!);
                Assert.Equal(a.Observations, b.Observations);
            }
        }

        [Fact]
        public void DifferentSeeds_ProduceDifferentMaps()
        {
            var a = TestData.RunG1(32, 1);
            var b = TestData.RunG1(32, 2);
            Assert.NotEqual(a.Tiles!, b.Tiles!);
        }

        /// <summary>
        /// Regressão de determinismo entre plataformas. Hashes obtidos na primeira execução (Linux x64, .NET 8).
        /// Se este teste falhar no Windows com o mesmo código, o determinismo entre plataformas está quebrado.
        /// Se o algoritmo mudar de propósito, atualize os valores e registre no CHANGELOG.
        /// </summary>
        [Theory]
        [InlineData(1, "9dd715db771aea0c")]
        [InlineData(2, "3b1930816d8381be")]
        public void GoldenHash_IsStableAcrossPlatforms(int seed, string expectedHex)
        {
            var r = TestData.RunG1(32, (ulong)seed);
            Assert.True(r.Success);
            Assert.Equal(expectedHex, TestData.Hash(r.Tiles!).ToString("x16"));
        }

        [Theory]
        [InlineData(32, 300)]
        [InlineData(64, 60)]
        public void Result_HasNoInvalidNeighborPairs(int size, int seeds)
        {
            var ts = TestData.Tileset;
            var solver = new WfcSolver(ts, size + 2, size + 2);
            int successes = 0;
            for (ulong seed = 100; seed < 100 + (ulong)seeds; seed++)
            {
                var r = TestData.RunG1(size, seed, solver);
                if (!r.Success) continue;
                successes++;
                Assert.Equal(0, AdjacencyValidator.CountInvalidPairs(ts, r.Tiles!, r.Width, r.Height));
            }
            Assert.True(successes > 0);
        }

        [Fact]
        public void ZeroWeightTile_NeverAppearsInFreeCells()
        {
            var ts = TestData.Tileset;
            int border = ts.IndexOf("border");
            for (ulong seed = 0; seed < 50; seed++)
            {
                var layout = TestData.Layout(32, seed);
                var r = new WfcSolver(ts, layout.Width, layout.Height).Run(seed, layout.FixedTiles);
                for (int c = 0; c < layout.CellCount; c++)
                    if (layout.FixedTiles[c] < 0) Assert.True(r.Tiles![c] != border);
            }
        }

        [Fact]
        public void FixedCells_AreRespected()
        {
            var ts = TestData.Tileset;
            for (ulong seed = 0; seed < 30; seed++)
            {
                var layout = TestData.Layout(32, seed);
                var fixedTiles = (int[])layout.FixedTiles.Clone();

                // Além da borda e das âncoras, fixa algumas células internas aleatórias com módulos de peso > 0.
                var rng = new Pcg32(seed, 99);
                for (int k = 0; k < 15; k++)
                {
                    int x = 1 + rng.NextInt(32), y = 1 + rng.NextInt(32);
                    int c = y * layout.Width + x;
                    if (fixedTiles[c] < 0) fixedTiles[c] = rng.NextInt(2) == 0 ? ts.IndexOf("forest") : ts.IndexOf("hill");
                }

                var r = new WfcSolver(ts, layout.Width, layout.Height).Run(seed, fixedTiles);
                if (!r.Success) continue; // fixações aleatórias podem ser insolúveis
                for (int c = 0; c < fixedTiles.Length; c++)
                    if (fixedTiles[c] >= 0) Assert.Equal(fixedTiles[c], r.Tiles![c]);
                Assert.Equal(0, AdjacencyValidator.CountInvalidPairs(ts, r.Tiles!, r.Width, r.Height));
            }
        }

        [Fact]
        public void ImpossibleFixedCells_FailWithInitialContradiction()
        {
            var ts = TestData.Tileset;
            var fixedTiles = Enumerable.Repeat(-1, 25).ToArray();
            fixedTiles[12] = ts.IndexOf("mountain");
            fixedTiles[13] = ts.IndexOf("lake"); // mountain–lake é proibido
            var r = new WfcSolver(ts, 5, 5).Run(1, fixedTiles);
            Assert.False(r.Success);
            Assert.Equal(WfcFailureReason.InitialContradiction, r.FailureReason);
            Assert.Null(r.Tiles);
        }

        [Fact]
        public void RestrictiveTileset_TriggersBacktrackingAndStillValid()
        {
            var ts = TestData.ThreeColoringTileset();
            var solver = new WfcSolver(ts, 20, 20);
            int totalBacktracks = 0, totalContradictions = 0, successes = 0;
            for (ulong seed = 0; seed < 50; seed++)
            {
                var r = solver.Run(seed);
                totalBacktracks += r.Backtracks;
                totalContradictions += r.Contradictions;
                Assert.True(r.Backtracks <= r.Contradictions + r.Restarts * 1000);
                if (!r.Success) continue;
                successes++;
                Assert.Equal(0, AdjacencyValidator.CountInvalidPairs(ts, r.Tiles!, 20, 20));
            }
            Assert.True(totalContradictions > 0, "o tileset restritivo deveria gerar contradições");
            Assert.True(totalBacktracks > 0, "o contador de backtracks deveria passar de zero");
            Assert.True(successes > 0, "o backtracking deveria recuperar ao menos alguns mapas");
        }

        [Fact]
        public void BacktrackLimit_LeadsToRestartsThenFailure()
        {
            var ts = TestData.ThreeColoringTileset();
            var opts = new WfcOptions { MaxBacktracksPerAttempt = 0, MaxRestarts = 2 };
            var solver = new WfcSolver(ts, 20, 20);
            bool sawLimitFailure = false;
            for (ulong seed = 0; seed < 50 && !sawLimitFailure; seed++)
            {
                var r = solver.Run(seed, null, null, opts);
                if (r.Success) continue;
                Assert.Equal(WfcFailureReason.BacktrackLimit, r.FailureReason);
                Assert.Equal(2, r.Restarts);
                sawLimitFailure = true;
            }
            Assert.True(sawLimitFailure);
        }

        [Fact]
        public void Boost_ChangesDistributionWithoutBreakingAdjacency()
        {
            var ts = TestData.Tileset;
            int forest = ts.IndexOf("forest");
            const int size = 32, seeds = 40;
            long baseForest = 0, boostedForest = 0, interior = 0;
            for (ulong seed = 0; seed < seeds; seed++)
            {
                var layout = TestData.Layout(size, seed);
                var solver = new WfcSolver(ts, layout.Width, layout.Height);
                var plain = solver.Run(seed, layout.FixedTiles);

                // Cromossomo: impulsiona forest em todas as células da metade esquerda.
                var gene = new int[layout.CellCount];
                for (int c = 0; c < gene.Length; c++) gene[c] = (c % layout.Width) < layout.Width / 2 ? forest : -1;
                var boosted = solver.Run(seed, layout.FixedTiles, new BoostedWeights(ts, gene, 50.0));

                Assert.True(plain.Success && boosted.Success);
                Assert.Equal(0, AdjacencyValidator.CountInvalidPairs(ts, boosted.Tiles!, boosted.Width, boosted.Height));
                for (int c = 0; c < layout.CellCount; c++)
                {
                    if (gene[c] != forest || layout.FixedTiles[c] >= 0) continue;
                    interior++;
                    if (plain.Tiles![c] == forest) baseForest++;
                    if (boosted.Tiles![c] == forest) boostedForest++;
                }
            }
            double pBase = (double)baseForest / interior, pBoost = (double)boostedForest / interior;
            Assert.True(pBoost > pBase + 0.2, $"forest na região impulsionada: {pBase:P1} → {pBoost:P1}");
        }

        [Fact]
        public void Boost_NeverResurrectsRemovedTile()
        {
            // Um módulo proibido pela vizinhança não aparece, por maior que seja o boost.
            var ts = TestData.Tileset;
            int mountain = ts.IndexOf("mountain"), lake = ts.IndexOf("lake");
            var fixedTiles = Enumerable.Repeat(-1, 9 * 9).ToArray();
            fixedTiles[4 * 9 + 4] = mountain;
            var gene = Enumerable.Repeat(lake, 81).ToArray();
            for (ulong seed = 0; seed < 30; seed++)
            {
                var r = new WfcSolver(ts, 9, 9).Run(seed, fixedTiles, new BoostedWeights(ts, gene, 1e6));
                if (!r.Success) continue;
                foreach (int nb in new[] { 3 * 9 + 4, 5 * 9 + 4, 4 * 9 + 3, 4 * 9 + 5 })
                    Assert.True(r.Tiles![nb] != lake);
                Assert.Equal(0, AdjacencyValidator.CountInvalidPairs(ts, r.Tiles!, 9, 9));
            }
        }
    }
}
