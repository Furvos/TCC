using System;
using System.IO;
using System.Linq;
using Wfc.Core.Layout;
using Wfc.Core.Tiles;
using Wfc.Evaluation;
using Wfc.Evolution;
using Wfc.IO;
using Xunit;

namespace Wfc.Evolution.Tests
{
    /// <summary>
    /// FI-2Pop (D-039). Mapas 16×16 sem exigência de presença, para a população factível aparecer em poucas épocas
    /// e as duas populações poderem ser testadas juntas.
    /// </summary>
    public class Fi2PopTests
    {
        private static Tileset? _ts;
        private static Tileset Ts => _ts ??= TilesetLoader.LoadFile(Path.Combine(AppContext.BaseDirectory, "TestData", "tileset.json"));

        private static Fi2PopWfc New(ulong seed, PresenceRequirement? presence = null)
        {
            var anchors = AnchorSampler.Sample(seed, 16, 16);
            var layout = MapLayout.Create(16, 16, anchors, Ts.IndexOf("border"), Ts.IndexOf("grass"));
            return new Fi2PopWfc(Ts, new TileRoles(Ts), layout, seed, seed, new GaParameters(),
                new ViolationNormalization { Conn = 1, River = 184, Mountain = 9, Presence = 20 },
                presence ?? PresenceRequirement.None);
        }

        /// <summary>Roda até haver as duas populações (ou o limite de épocas).</summary>
        private static Fi2PopWfc RunUntilBoth(ulong seed, int maxEpochs = 200)
        {
            var fi = New(seed);
            fi.Initialize();
            for (int e = 0; e < maxEpochs && fi.Feasible.Count == 0; e++) fi.Step();
            return fi;
        }

        [Fact]
        public void Individuals_AreRoutedByFeasibility_WithTheRightFitness()
        {
            var fi = RunUntilBoth(21);
            Assert.True(fi.Feasible.Count > 0, "a população factível deveria aparecer em 16×16 sem exigência de presença");
            for (int k = 0; k < 10; k++) fi.Step();
            foreach (var x in fi.Feasible)
            {
                Assert.True(x.Evaluation.Feasible);
                Assert.Equal(x.Evaluation.Quality, x.Fitness, 12);
            }
            foreach (var x in fi.Infeasible)
            {
                Assert.False(x.Evaluation.Feasible);
                Assert.Equal(-x.Evaluation.ViolationSum, x.Fitness, 12);
            }
        }

        [Fact]
        public void ChildrenAreSplitHalfAndHalf_OrAllFromTheNonEmptyPopulation()
        {
            var fi = New(23);
            fi.Initialize();
            for (int e = 0; e < 200; e++)
            {
                bool bothBefore = fi.Feasible.Count > 0 && fi.Infeasible.Count > 0;
                bool onlyInfeasible = fi.Feasible.Count == 0;
                long gens = fi.Generations;
                fi.Step();
                var log = fi.Log.Last();
                Assert.Equal(gens + 50, fi.Generations);
                if (bothBefore)
                {
                    Assert.Equal(25, log.ChildrenFromFeasible);
                    Assert.Equal(25, log.ChildrenFromInfeasible);
                }
                else if (onlyInfeasible)
                {
                    Assert.Equal(0, log.ChildrenFromFeasible);
                    Assert.Equal(50, log.ChildrenFromInfeasible);
                }
                Assert.True(fi.Feasible.Count <= 60 && fi.Infeasible.Count <= 60);
                Assert.Equal(log.ChildrenFromFeasible + log.ChildrenFromInfeasible, 50);
            }
        }

        [Fact]
        public void PopulationsNeverEmpty_AndEachBestNeverGetsWorse()
        {
            var fi = RunUntilBoth(25);
            Assert.True(fi.Feasible.Count > 0);
            double bestF = fi.Feasible.Max(x => x.Fitness);
            double bestI = fi.Infeasible.Count > 0 ? fi.Infeasible.Max(x => x.Fitness) : double.NegativeInfinity;
            bool hadInfeasible = fi.Infeasible.Count > 0;
            for (int e = 0; e < 30; e++)
            {
                fi.Step();
                Assert.True(fi.Feasible.Count > 0, "a factível não esvazia depois de ter indivíduos");
                Assert.True(fi.Feasible.Max(x => x.Fitness) >= bestF);
                bestF = fi.Feasible.Max(x => x.Fitness);
                if (hadInfeasible)
                {
                    Assert.True(fi.Infeasible.Count > 0, "a infactível não esvazia depois de ter indivíduos");
                    Assert.True(fi.Infeasible.Max(x => x.Fitness) >= bestI);
                    bestI = fi.Infeasible.Max(x => x.Fitness);
                }
            }
        }

        [Fact]
        public void MigrationCounts_MatchTheRouting()
        {
            var fi = RunUntilBoth(27);
            int fToI = 0, iToF = 0;
            for (int e = 0; e < 20; e++)
            {
                fi.Step();
                fToI += fi.Log.Last().MigrationsFeasibleToInfeasible;
                iToF += fi.Log.Last().MigrationsInfeasibleToFeasible;
                Assert.InRange(fi.Log.Last().MigrationsFeasibleToInfeasible, 0, fi.Log.Last().ChildrenFromFeasible);
                Assert.InRange(fi.Log.Last().MigrationsInfeasibleToFeasible, 0, fi.Log.Last().ChildrenFromInfeasible);
            }
            Assert.True(fToI + iToF > 0, "com as duas populações ativas, deveria haver migração");
        }

        [Fact]
        public void SameSeeds_GiveSameRun()
        {
            var a = New(29);
            var b = New(29);
            a.Initialize();
            b.Initialize();
            for (int e = 0; e < 40; e++)
            {
                a.Step();
                b.Step();
            }
            Assert.Equal(a.Feasible.Select(x => x.Fitness).ToArray(), b.Feasible.Select(x => x.Fitness).ToArray());
            Assert.Equal(a.Infeasible.Select(x => x.Fitness).ToArray(), b.Infeasible.Select(x => x.Fitness).ToArray());
            Assert.Equal(a.Best.Genes, b.Best.Genes);
        }

        [Fact]
        public void Best_PrefersFeasible_ThenQuality()
        {
            var fi = RunUntilBoth(31);
            Assert.True(fi.Best.Evaluation.Feasible);
            Assert.Equal(fi.Feasible.Max(x => x.Evaluation.Quality), fi.Best.Evaluation.Quality, 12);
        }
    }
}
