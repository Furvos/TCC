using System;
using System.IO;
using System.Linq;
using Wfc.Core.Layout;
using Wfc.Core.Random;
using Wfc.Core.Tiles;
using Wfc.Evaluation;
using Wfc.Evolution;
using Wfc.IO;
using Xunit;

namespace Wfc.Evolution.Tests
{
    public class GeneticTests
    {
        private static Tileset? _ts;
        private static Tileset Ts => _ts ??= TilesetLoader.LoadFile(Path.Combine(AppContext.BaseDirectory, "TestData", "tileset.json"));

        private static MapLayout Layout(int size, ulong seed)
        {
            var anchors = AnchorSampler.Sample(seed, size, size);
            return MapLayout.Create(size, size, anchors, Ts.IndexOf("border"), Ts.IndexOf("grass"));
        }

        private static GeneticWfc NewGa(int size, ulong seed, GaParameters? p = null) =>
            new GeneticWfc(Ts, new TileRoles(Ts), Layout(size, seed), seed, seed, p ?? new GaParameters(), e => -e.ViolationSum,
                new ViolationNormalization { Conn = 1, River = 184, Mountain = 9, Presence = 20 });

        [Fact]
        public void Crossover2D_TakesOneRegionFromEachParent()
        {
            const int w = 7, h = 5;
            var a = Enumerable.Repeat(1, w * h).ToArray();
            var b = Enumerable.Repeat(2, w * h).ToArray();
            var rng = new Pcg32(1, 1);
            int horizontal = 0, vertical = 0;
            for (int k = 0; k < 400; k++)
            {
                var c = GeneticOperators.Crossover2D(a, b, w, h, ref rng);
                // Corte horizontal: linhas [0, cut) do primeiro pai. Vertical: colunas [0, cut).
                int rowCut = -1;
                for (int y = 0; y <= h; y++)
                {
                    bool prefixRows = Enumerable.Range(0, w * h).All(i => c[i] == (i / w < y ? 1 : 2));
                    if (prefixRows) rowCut = y;
                }
                int colCut = -1;
                for (int x = 0; x <= w; x++)
                {
                    bool prefixCols = Enumerable.Range(0, w * h).All(i => c[i] == (i % w < x ? 1 : 2));
                    if (prefixCols) colCut = x;
                }
                Assert.True(rowCut >= 1 && rowCut <= h - 1 || colCut >= 1 && colCut <= w - 1,
                    "o filho deve ser um corte horizontal ou vertical, com os dois pais presentes");
                if (rowCut >= 1 && rowCut <= h - 1) horizontal++;
                else vertical++;
            }
            Assert.InRange(horizontal, 150, 250); // 50% cada orientação
            Assert.InRange(vertical, 150, 250);
        }

        [Fact]
        public void Mutation_RespectsFixedCellsAndRate()
        {
            const int n = 20_000;
            var fixedTiles = Enumerable.Range(0, n).Select(i => i % 10 == 0 ? 7 : -1).ToArray();
            var genes = Enumerable.Range(0, n).Select(i => fixedTiles[i] >= 0 ? 7 : 0).ToArray();
            var rng = new Pcg32(3, 1);
            GeneticOperators.Mutate(genes, 0.04, new[] { 5 }, fixedTiles, ref rng);
            int changed = 0, free = 0;
            for (int i = 0; i < n; i++)
            {
                if (fixedTiles[i] >= 0)
                {
                    Assert.Equal(7, genes[i]);
                    continue;
                }
                free++;
                if (genes[i] == 5) changed++;
                else Assert.Equal(0, genes[i]);
            }
            double rate = (double)changed / free;
            Assert.True(rate > 0.035 && rate < 0.045, $"taxa de mutação {rate}");
        }

        [Fact]
        public void RandomGenes_UseFixedTilesAndNeverBorderInFreeCells()
        {
            var layout = Layout(16, 5);
            var ga = NewGa(16, 5);
            ga.Initialize();
            int border = Ts.IndexOf("border");
            foreach (var ind in ga.Population)
            for (int c = 0; c < layout.CellCount; c++)
            {
                if (layout.FixedTiles[c] >= 0) Assert.Equal(layout.FixedTiles[c], ind.Genes[c]);
                else Assert.True(ind.Genes[c] != border);
            }
        }

        [Fact]
        public void Tournament_LargeTournamentPicksTheBest()
        {
            var ga = NewGa(16, 7);
            ga.Initialize();
            var rng = new Pcg32(9, 9);
            double best = ga.Population.Max(i => i.Fitness);
            var winner = GeneticWfc.Tournament(ga.Population, 500, ref rng);
            Assert.Equal(best, winner.Fitness, 12);

            // Torneio de 1 = sorteio uniforme: em 6000 sorteios, cada um dos 60 sai ~100 vezes.
            var counts = ga.Population.ToDictionary(i => i, _ => 0);
            for (int k = 0; k < 6000; k++) counts[GeneticWfc.Tournament(ga.Population, 1, ref rng)]++;
            Assert.True(counts.Values.All(v => v > 50 && v < 160));
        }

        [Fact]
        public void Express_ReencodesGenesToTheGeneratedMap_AndIsDeterministic()
        {
            var ga = NewGa(16, 11);
            var layout = Layout(16, 11);
            var rng = new Pcg32(11, 2);
            var alphabet = Enumerable.Range(0, Ts.Count).Where(t => Ts[t].Weight > 0).ToArray();
            var genes = GeneticOperators.RandomGenes(alphabet, layout.FixedTiles, ref rng);

            var a = ga.Express((int[])genes.Clone());
            Assert.NotNull(a.Tiles);
            Assert.Equal(a.Tiles!, a.Genes); // re-encoding: o cromossomo passa a ser o mapa gerado

            var b = NewGa(16, 11).Express((int[])genes.Clone()); // outra instância, mesma seed do WFC
            Assert.Equal(a.Tiles!, b.Tiles!);
            Assert.Equal(a.Fitness, b.Fitness, 12);
        }

        [Fact]
        public void Step_KeepsSizesCountsGenerations_AndBestNeverGetsWorse()
        {
            var p = new GaParameters();
            var ga = NewGa(16, 13, p);
            ga.Initialize();
            Assert.Equal(p.PopMax, ga.Population.Count);
            Assert.Equal(p.PopMax, ga.Generations);
            double best = ga.Best.Fitness;
            for (int epoch = 1; epoch <= 15; epoch++)
            {
                ga.Step();
                Assert.Equal(p.PopMax, ga.Population.Count);
                Assert.Equal(p.PopMax + (long)epoch * p.PopMin, ga.Generations);
                Assert.True(ga.Best.Fitness >= best, "reinserção elitista: o melhor nunca piora");
                best = ga.Best.Fitness;
            }
        }

        [Fact]
        public void SameSeeds_GiveSameEvolution()
        {
            var a = NewGa(16, 17);
            var b = NewGa(16, 17);
            a.Initialize();
            b.Initialize();
            for (int epoch = 0; epoch < 8; epoch++)
            {
                a.Step();
                b.Step();
                Assert.Equal(a.Population.Select(i => i.Fitness).ToArray(), b.Population.Select(i => i.Fitness).ToArray());
            }
            Assert.Equal(a.Best.Genes, b.Best.Genes);
        }

        [Fact]
        public void GaImprovesOverInitialPopulation()
        {
            var ga = NewGa(16, 19);
            ga.Initialize();
            double initial = ga.Best.Fitness;
            for (int epoch = 0; epoch < 40; epoch++) ga.Step();
            Assert.True(ga.Best.Fitness > initial, $"melhor inicial {initial}, final {ga.Best.Fitness}");
        }
    }
}
